using System.Globalization;
using Microsoft.Data.Sqlite;

namespace DuLichChatbot;

public interface ITravelRepository
{
    TravelSnapshot GetSnapshot();
    long CreateSession(DateTime now);
    void DeleteLoggedMessages(long sessionId, DateTime startedAt);
    void LogMessage(long sessionId, string role, string content, bool isAnswered, DateTime now);
    void LogUsage(long sessionId, DateTime now, string model, int promptTokens, int completionTokens, decimal costUsd, bool guardRetry);
    UsageSummary GetUsageSummary(DateTime now);
}

/// <summary>
/// Đọc dữ liệu du lịch từ SQLite. Dữ liệu được lưu đệm 30 giây: nhóm sửa CSV, chạy lại build_db.py thì chatbot
/// dùng dữ liệu mới mà không cần khởi động lại. Mọi câu lệnh là cố định, giá trị truyền qua tham số.
/// </summary>
public sealed class SqliteTravelRepository : ITravelRepository
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);
    private readonly string _connectionString;
    private readonly object _lock = new();
    private TravelSnapshot? _cache;
    private DateTime _cacheAtUtc;

    public SqliteTravelRepository(string dbPath)
    {
        _connectionString = $"Data Source={dbPath};Mode=ReadWrite";
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "CREATE TABLE IF NOT EXISTS llm_usage (usage_id INTEGER PRIMARY KEY, session_id INTEGER, created_at TEXT NOT NULL, " +
            "model TEXT NOT NULL, prompt_tokens INTEGER NOT NULL, completion_tokens INTEGER NOT NULL, cost_usd REAL NOT NULL, " +
            "guard_retry INTEGER NOT NULL DEFAULT 0)";
        cmd.ExecuteNonQuery();
    }

    public TravelSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            if (_cache is not null && DateTime.UtcNow - _cacheAtUtc < CacheTtl) return _cache;
            _cache = Load();
            _cacheAtUtc = DateTime.UtcNow;
            return _cache;
        }
    }

    public long CreateSession(DateTime now)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO chat_sessions(started_at, channel) VALUES ($t, 'web'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", Stamp(now));
        return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public void LogMessage(long sessionId, string role, string content, bool isAnswered, DateTime now)
    {
        if (GoiChiaSe.Bat) return;   // bản gửi người khác: nội dung chỉ nằm ở lịch sử trong thư mục riêng, không nằm trong thư mục chương trình
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO chat_messages(session_id, role, content, is_answered, created_at) VALUES ($s, $r, $c, $a, $t)";
        cmd.Parameters.AddWithValue("$s", sessionId);
        cmd.Parameters.AddWithValue("$r", role);
        cmd.Parameters.AddWithValue("$c", content);
        cmd.Parameters.AddWithValue("$a", isAnswered ? 1 : 0);
        cmd.Parameters.AddWithValue("$t", Stamp(now));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Xóa nội dung tin nhắn của một phiên trong nhật ký. So cả thời điểm bắt đầu vì build_db.py dựng lại CSDL thì số phiên đếm lại từ 1.</summary>
    public void DeleteLoggedMessages(long sessionId, DateTime startedAt)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM chat_messages WHERE session_id IN (SELECT session_id FROM chat_sessions WHERE session_id = $s AND started_at = $t)";
        cmd.Parameters.AddWithValue("$s", sessionId);
        cmd.Parameters.AddWithValue("$t", Stamp(startedAt));
        cmd.ExecuteNonQuery();
    }

    public void LogUsage(long sessionId, DateTime now, string model, int promptTokens, int completionTokens, decimal costUsd, bool guardRetry)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO llm_usage(session_id, created_at, model, prompt_tokens, completion_tokens, cost_usd, guard_retry) " +
                          "VALUES ($s, $t, $m, $p, $c, $cost, $g)";
        cmd.Parameters.AddWithValue("$s", sessionId);
        cmd.Parameters.AddWithValue("$t", Stamp(now));
        cmd.Parameters.AddWithValue("$m", model);
        cmd.Parameters.AddWithValue("$p", promptTokens);
        cmd.Parameters.AddWithValue("$c", completionTokens);
        cmd.Parameters.AddWithValue("$cost", (double)costUsd);
        cmd.Parameters.AddWithValue("$g", guardRetry ? 1 : 0);
        cmd.ExecuteNonQuery();
    }

    public UsageSummary GetUsageSummary(DateTime now)
    {
        using var conn = Open();
        (int Calls, long Tokens, decimal Cost) Sum(string where)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(prompt_tokens + completion_tokens), 0), COALESCE(SUM(cost_usd), 0.0) " +
                              "FROM llm_usage " + where;
            cmd.Parameters.AddWithValue("$d", now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            using var r = cmd.ExecuteReader();
            r.Read();
            return (r.GetInt32(0), r.GetInt64(1), (decimal)r.GetDouble(2));
        }
        var all = Sum("");
        var today = Sum("WHERE substr(created_at, 1, 10) = $d");
        return new UsageSummary(all.Calls, all.Tokens, all.Cost, today.Calls, today.Tokens, today.Cost);
    }

    private static string Stamp(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON";
        pragma.ExecuteNonQuery();
        return conn;
    }

    private static double? Num(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetDouble(i);
    private static string? Str(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    private TravelSnapshot Load()
    {
        using var conn = Open();
        var diemDens = Query(conn,
            "SELECT d.diem_den_id, d.ma, d.ten, d.quoc_gia, d.vung, d.pham_vi, d.loai_hinh, d.mo_ta_ngan, d.khi_hau, d.so_ngay_tu, d.so_ngay_den, " +
            "d.muc_chi_phi, d.di_chuyen, d.luu_y, d.nguon_url, n.giay_phep, d.nguon_id " +
            "FROM diem_den d JOIN nguon_du_lieu n ON n.nguon_id = d.nguon_id ORDER BY d.diem_den_id",
            r => new DiemDen(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5),
                r.GetString(6), r.GetString(7), r.GetString(8), r.GetInt32(9), r.GetInt32(10), r.GetInt32(11), r.GetString(12), Str(r, 13),
                Str(r, 14), Str(r, 15), r.GetInt32(16)));
        var diaDiems = Query(conn,
            "SELECT dia_diem_id, diem_den_id, ten, loai, khu_vuc, mo_ta, thoi_luong_gio, buoi, uu_tien, ngoai_thanh, luu_y, nguon_id, nguon_url " +
            "FROM dia_diem ORDER BY diem_den_id, uu_tien, dia_diem_id",
            r => new DiaDiem(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5),
                r.GetDouble(6), r.GetString(7), r.GetInt32(8), r.GetInt32(9) == 1, Str(r, 10), r.GetInt32(11), Str(r, 12)));
        var monAns = Query(conn,
            "SELECT mon_an_id, diem_den_id, ten, loai, mo_ta, goi_y_noi_an FROM mon_an ORDER BY diem_den_id, mon_an_id",
            r => new MonAn(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), Str(r, 5)));
        var luuTrus = Query(conn,
            "SELECT luu_tru_id, diem_den_id, khu_vuc, loai_hinh, phu_hop, muc_gia, mo_ta FROM luu_tru ORDER BY diem_den_id, muc_gia",
            r => new LuuTru(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt32(5), r.GetString(6)));
        var thangs = Query(conn,
            "SELECT diem_den_id, thang, muc_do, ghi_chu FROM thang_du_lich ORDER BY diem_den_id, thang",
            r => new ThangDuLich(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), Str(r, 3)));
        var tenGois = Query(conn, "SELECT cach_goi, diem_den_id FROM ten_goi_khac",
            r => new TenGoiKhac(r.GetString(0), r.GetInt32(1)));
        var taiLieus = Query(conn, "SELECT tai_lieu_id, diem_den_id, loai, tieu_de, noi_dung FROM tai_lieu ORDER BY tai_lieu_id",
            r => new TaiLieu(r.GetInt32(0), r.IsDBNull(1) ? null : r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4)));
        var coSos = Query(conn,
            "SELECT co_so_id, diem_den_id, loai, ten, khu_vuc, dia_chi, chi_duong, dien_thoai, gio_mo_cua, gia, website, mo_ta, ngay_cap_nhat, nguon_url, nguon_id " +
            "FROM co_so_tham_khao ORDER BY diem_den_id, co_so_id",
            r => new CoSo(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), Str(r, 4), Str(r, 5), Str(r, 6), Str(r, 7),
                Str(r, 8), Str(r, 9), Str(r, 10), Str(r, 11), Str(r, 12), r.GetString(13), r.GetInt32(14)));
        // Các bảng thêm từ bản 2.0: CSDL cũ không có thì bỏ qua, chatbot vẫn chạy
        var tables = Query(conn, "SELECT name FROM sqlite_master WHERE type = 'table'", r => r.GetString(0)).ToHashSet();
        List<T> Optional<T>(string table, string sql, Func<SqliteDataReader, T> map) => tables.Contains(table) ? Query(conn, sql, map) : [];
        var tinhDiemDen = Optional("tinh_thanh_diem_den", "SELECT tinh_id, diem_den_id FROM tinh_thanh_diem_den ORDER BY rowid",
            r => (Tinh: r.GetInt32(0), DiemDen: r.GetInt32(1))).ToLookup(x => x.Tinh, x => x.DiemDen);
        return new TravelSnapshot(diemDens, diaDiems, monAns, luuTrus, thangs, tenGois, taiLieus, coSos)
        {
            TinhThanhs = Optional("tinh_thanh", "SELECT tinh_id, ten, loai, gom_tinh_cu, vung, dac_diem, khi_hau, diem_noi_bat, mon_nen_thu FROM tinh_thanh ORDER BY tinh_id",
                r => new TinhThanh(r.GetInt32(0), r.GetString(1), r.GetString(2) == "thanh_pho",
                    (Str(r, 3) ?? "").Split(", ", StringSplitOptions.RemoveEmptyEntries), r.GetString(4), r.GetString(5), r.GetString(6),
                    r.GetString(7), r.GetString(8), tinhDiemDen[r.GetInt32(0)].ToList())),
            VungKhiHaus = Optional("vung_khi_hau", "SELECT ten, khi_hau, thoi_diem FROM vung_khi_hau ORDER BY vung_id",
                r => new VungKhiHau(r.GetString(0), r.GetString(1), r.GetString(2))),
            SoKhanCaps = Optional("so_khan_cap", "SELECT quoc_gia, canh_sat, cap_cuu, cuu_hoa, canh_sat_du_lich, ghi_chu, ngay_kiem_tra, nguon_url FROM so_khan_cap",
                r => new SoKhanCap(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), Str(r, 4), Str(r, 5), r.GetString(6), r.GetString(7))),
            HoTros = Optional("co_so_ho_tro", "SELECT ho_tro_id, loai, diem_den_id, quoc_gia, nuoc_dai_dien, ten, ten_ban_dia, dia_chi, dien_thoai, website, vi_do, kinh_do, " +
                "khoang_cach_km, ngay_kiem_tra, nguon_id, nguon_url FROM co_so_ho_tro ORDER BY ho_tro_id",
                r => new HoTro(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.GetString(3), Str(r, 4), r.GetString(5), Str(r, 6), Str(r, 7), Str(r, 8), Str(r, 9),
                    Num(r, 10), Num(r, 11), Num(r, 12), r.GetString(13), r.GetInt32(14), r.GetString(15))),
            QuanAns = tables.Contains("quan_an") && tables.Contains("khu_vuc") ? LoadQuan(conn) : [],
            KhuVucs = _khuVucs,
            ToaDo = Optional("toa_do_diem_den", "SELECT diem_den_id, vi_do, kinh_do FROM toa_do_diem_den",
                r => (Id: r.GetInt32(0), Lat: r.GetDouble(1), Lon: r.GetDouble(2))).ToDictionary(x => x.Id, x => (x.Lat, x.Lon)),
        };
    }

    private string _dauQuan = "";
    private List<QuanAn> _quanAns = [];
    private List<KhuVuc> _khuVucs = [];

    /// <summary>Gần 20.000 quán và 13.000 khu vực: chỉ đọc lại khi bảng thay đổi, không đọc lại mỗi 30 giây.</summary>
    private List<QuanAn> LoadQuan(SqliteConnection conn)
    {
        var dau = Query(conn, "SELECT (SELECT COUNT(*) || '|' || TOTAL(vi_do + kinh_do) || '|' || TOTAL(LENGTH(ten) + LENGTH(COALESCE(dia_chi, ''))) FROM quan_an) || '|' || " +
            "(SELECT COUNT(*) || '|' || TOTAL(vi_do + kinh_do) || '|' || TOTAL(LENGTH(ten) + so_quan) FROM khu_vuc)", r => r.GetString(0))[0];
        if (dau == _dauQuan) return _quanAns;
        // Tên phường, quận, tỉnh, loại lặp lại nhiều: dùng chung một chuỗi cho đỡ tốn bộ nhớ
        var kho = new Dictionary<string, string>();
        string? Chung(string? t) => t is null ? null : kho.TryGetValue(t, out var c) ? c : kho[t] = t;
        _khuVucs = Query(conn, "SELECT khu_vuc_id, ten, loai, cap, thuoc, tinh, vi_do, kinh_do, so_quan FROM khu_vuc ORDER BY khu_vuc_id",
            r => new KhuVuc(r.GetInt32(0), r.GetString(1), Chung(r.GetString(2))!, Chung(Str(r, 3)), Chung(Str(r, 4)), Chung(r.GetString(5))!, r.GetDouble(6), r.GetDouble(7), r.GetInt32(8)));
        _quanAns = Query(conn, "SELECT quan_an_id, ten, loai, mon, dia_chi, co_so_nha, duong, phuong_xa, tinh, phuong_xa_cu, quan_huyen_cu, vi_do, kinh_do FROM quan_an ORDER BY quan_an_id",
            r => new QuanAn(r.GetInt32(0), r.GetString(1), Chung(r.GetString(2))!, Chung(Str(r, 3)), Str(r, 4), r.GetInt32(5) == 1, Chung(Str(r, 6)), Chung(r.GetString(7))!, Chung(r.GetString(8))!,
                Chung(Str(r, 9)), Chung(r.GetString(10))!, r.GetDouble(11), r.GetDouble(12)));
        _dauQuan = dau;
        return _quanAns;
    }

    private static List<T> Query<T>(SqliteConnection conn, string sql, Func<SqliteDataReader, T> map)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        var list = new List<T>();
        while (reader.Read()) list.Add(map(reader));
        return list;
    }
}
