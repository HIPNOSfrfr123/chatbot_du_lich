using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>Một phiên bản trong chuỗi tối ưu. Mỗi phiên bản chỉ đổi MỘT yếu tố so với bản nền (thường là phiên bản ngay trước).</summary>
public sealed record PhienBan(string Ten, string BanNen, string ThayDoi, bool PromptGon, bool ChiaTheoMuc, int TopK, bool LocMetadata, bool TomTat, bool Sql);

/// <summary>
/// Thí nghiệm tối ưu trên 30 câu baseline (tests/thuc_nghiem/testset_v1.json): dotnet run -- --thuc-nghiem [--phien-ban v0,v1] [--lan 3].
/// Tách khỏi luồng trả lời của sản phẩm: không ghi lịch sử, không qua bộ kiểm tra số liệu, temperature = 0.
/// Câu 1-20 mỗi câu một phiên mới; câu 21-30 hỏi liên tục trong một phiên.
/// </summary>
public static class ThucNghiem
{
    public static readonly PhienBan[] TatCa =
    [
        new("v0", "", "Bản gốc: prompt dài, tài liệu cắt cứng 800 token, top-k 8, gửi toàn bộ lịch sử", false, false, 8, false, false, false),
        new("v1", "v0", "Rút gọn system prompt, giới hạn độ dài trả lời", true, false, 8, false, false, false),
        new("v2", "v1", "Chia tài liệu theo từng mục thay vì cắt cứng 800 token", true, true, 8, false, false, false),
        new("v3", "v2", "Top-k 8 xuống 4", true, true, 4, false, false, false),
        // v3 làm mất ý ở nhiều câu khi đo truy xuất, nên v4 quay về v2 (top-k 8) rồi mới thêm bộ lọc
        new("v4", "v2", "Lọc metadata: chỉ tìm trong tài liệu của điểm đến được hỏi", true, true, 8, true, false, false),
        new("v5", "v4", "Tóm tắt lịch sử và viết lại câu hỏi", true, true, 8, true, true, false),
        new("v6", "v5", "Lấy dữ liệu có cấu trúc bằng SQL, xếp lịch bằng code, chỉ thêm vài đoạn BM25", true, true, 8, true, true, true),
    ];

    private const int KyTuMoiDoan = 2500;   // khoảng 800 token (đo thực tế: khoảng 3,1 ký tự mỗi token)
    private const int ChongLan = 300;       // khoảng 12%
    private const int LuotGiuLai = 2;       // v5, v6: số lượt gần nhất gửi nguyên văn, phần cũ hơn nằm trong bản tóm tắt

    public static readonly string[] CotLog =
        ["version", "q_id", "token_vao", "token_ra", "t_tim_kiem_s", "t_tong_s", "answer", "lan", "so_lan_goi", "ky_tu_dau_vao", "cau_hoi_viet_lai"];

    private sealed record Cau(int Id, string Muc, string CauHoi, string DapAn);

    private const string PromptVietLai =
        "Bạn chuẩn bị câu hỏi cho hệ thống tìm kiếm du lịch. Từ TÓM TẮT CŨ, LƯỢT GẦN NHẤT và CÂU HỎI MỚI, viết đúng hai dòng, không thêm gì khác:\n" +
        "CÂU HỎI: <câu hỏi mới viết lại đầy đủ, thay \"ở đó\", \"nơi đó\", \"thế còn\" bằng tên địa điểm, tháng, ý đang hỏi; giữ nguyên ý, không trả lời>\n" +
        "TÓM TẮT: <tối đa 80 từ: số người, địa điểm, tháng, con số khách đã được trả lời, thứ tự các việc đã hỏi>";

    // ---------- Kho tài liệu: mọi mục đều mở đầu bằng mã nguồn trong ngoặc vuông ----------
    public static List<TaiLieu> ChiaTheoMuc(TravelSnapshot s)
    {
        var ds = new List<TaiLieu>();
        void Add(int dest, string loai, string ma, string tieuDe, string noiDung) => ds.Add(new TaiLieu(ds.Count + 1, dest, loai, tieuDe, $"[{ma}] {tieuDe}: {noiDung}"));
        foreach (var d in s.DiemDens)
        {
            var goi = s.TenGois.Where(t => t.DiemDenId == d.Id && t.CachGoi != d.Ten).Select(t => t.CachGoi).ToList();
            Add(d.Id, "tong_quan", $"diem_den:{d.Id}", d.Ten,
                $"({d.QuocGia}, {d.Vung}) {d.MoTa} Khí hậu: {d.KhiHau} Số ngày gợi ý: {d.NgayTu} đến {d.NgayDen} ngày. Chi phí tương đối: {ChiPhi(d.ChiPhi)}. Di chuyển: {d.DiChuyen}" +
                (string.IsNullOrWhiteSpace(d.LuuY) ? "" : $" Lưu ý: {d.LuuY}") + (goi.Count > 0 ? $" Tên gọi khác: {string.Join(", ", goi)}." : ""));
            Add(d.Id, "thoi_diem", $"thang_du_lich:{d.Id}", "Thời điểm đi " + d.Ten,
                string.Join("; ", s.Thangs.Where(t => t.DiemDenId == d.Id).OrderBy(t => t.Thang)
                    .Select(t => $"tháng {t.Thang}: {MucDo(t.MucDo)}" + (string.IsNullOrWhiteSpace(t.GhiChu) ? "" : $" ({t.GhiChu})"))) + ".");
            foreach (var x in s.DiaDiems.Where(x => x.DiemDenId == d.Id))
                Add(d.Id, "dia_diem", $"dia_diem:{x.Id}", $"{x.Ten} ({d.Ten})", $"khu vực {x.KhuVuc}. {x.MoTa}" + (x.LuuY is null ? "" : $" Lưu ý: {x.LuuY}"));
            var mon = s.MonAns.Where(x => x.DiemDenId == d.Id).ToList();
            if (mon.Count > 0) Add(d.Id, "am_thuc", "mon_an:" + string.Join(",", mon.Select(x => x.Id)), "Món nên thử ở " + d.Ten,
                string.Join("; ", mon.Select(x => $"{x.Ten} ({x.MoTa.TrimEnd('.')})")) + ".");
            var o = s.LuuTrus.Where(x => x.DiemDenId == d.Id).ToList();
            if (o.Count > 0) Add(d.Id, "luu_tru", "luu_tru:" + string.Join(",", o.Select(x => x.Id)), "Khu vực nên ở tại " + d.Ten,
                string.Join("; ", o.Select(x => $"{x.KhuVuc} ({x.LoaiHinh}, hợp {x.PhuHop}, giá tương đối {ChiPhi(x.MucGia)}): {x.MoTa.TrimEnd('.')}")) + ".");
            foreach (var x in s.TaiLieus.Where(x => x.DiemDenId == d.Id && x.Loai == "kinh_nghiem"))
                Add(d.Id, "kinh_nghiem", $"tai_lieu:{x.Id}", x.TieuDe, x.NoiDung);
            foreach (var x in s.CoSos.Where(x => x.DiemDenId == d.Id))
                Add(d.Id, "co_so", $"co_so_tham_khao:{x.Id}", $"{x.Ten} ({d.Ten})", string.Join("; ", new[]
                {
                    x.NgayCapNhat is null ? "Wikivoyage, không ghi ngày cập nhật" : $"Wikivoyage, cập nhật {x.NgayCapNhat}", Muc("địa chỉ", x.DiaChi), Muc("giờ", x.GioMoCua),
                    Muc("giá", x.Gia), Muc("điện thoại", x.DienThoai), Muc("website", x.Website), x.MoTa
                }.Where(v => !string.IsNullOrWhiteSpace(v))));
        }
        return ds;
    }

    /// <summary>v0, v1: nối mọi mục của một điểm đến thành khối chữ dài rồi cắt cứng theo số ký tự, có chồng lấn.</summary>
    public static List<TaiLieu> CatCung(TravelSnapshot s)
    {
        var ds = new List<TaiLieu>();
        foreach (var g in ChiaTheoMuc(s).GroupBy(x => x.DiemDenId))
        {
            var ten = s.DiemDens.First(d => d.Id == g.Key).Ten;
            var khoi = string.Join("\n", g.Select(x => x.NoiDung));
            for (int i = 0, n = 1; i < khoi.Length; i += KyTuMoiDoan - ChongLan, n++)
            {
                ds.Add(new TaiLieu(ds.Count + 1, g.Key, "khoi", $"{ten} (phần {n})", khoi.Substring(i, Math.Min(KyTuMoiDoan, khoi.Length - i))));
                if (i + KyTuMoiDoan >= khoi.Length) break;
            }
        }
        return ds;
    }

    private static string? Muc(string ten, string? v) => string.IsNullOrWhiteSpace(v) ? null : $"{ten}: {v}";
    private static string ChiPhi(int m) => m switch { 1 => "tiết kiệm", 2 => "trung bình", _ => "cao" };
    private static string MucDo(int m) => m switch { 3 => "rất nên đi", 2 => "đi được", _ => "không khuyến khích" };

    /// <summary>Ngữ cảnh đưa vào prompt của một phiên bản.</summary>
    private static string NguCanh(PhienBan v, TravelSnapshot s, RagIndex kho, string cauHoi, IReadOnlyList<string> cauTruoc, DateTime now)
    {
        if (v.Sql)
        {
            // Cùng ngữ cảnh với sản phẩm, thêm mã nguồn để mô hình ghi được "Nguồn: mã"
            var ctx = TravelRetriever.Build(s, cauHoi, cauTruoc, now, out var ids);
            foreach (var d in s.DiemDens.Where(d => ids.Contains(d.Id)))
            {
                ctx = ctx.Replace($"## ĐIỂM ĐẾN: {d.Ten} (", $"## [diem_den:{d.Id}] ĐIỂM ĐẾN: {d.Ten} (");
                foreach (var x in s.CoSos.Where(x => x.DiemDenId == d.Id)) ctx = ctx.Replace($"\n  - {x.Ten} (", $"\n  - [co_so_tham_khao:{x.Id}] {x.Ten} (");
                foreach (var x in s.DiaDiems.Where(x => x.DiemDenId == d.Id)) ctx = ctx.Replace($"\n- {x.Ten} [", $"\n- [dia_diem:{x.Id}] {x.Ten} [");
            }
            return ctx;
        }
        IReadOnlyCollection<int> loc = v.LocMetadata ? TravelRetriever.Detect(s, cauHoi, cauTruoc, now).Destinations.Select(d => d.Id).ToList() : [];
        var hits = kho.Search(TextUtil.Normalize(cauHoi), loc, v.TopK, 0.01);
        return $"Hôm nay: {now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.\n" +
               (hits.Count == 0 ? "Không tìm thấy tài liệu liên quan." : string.Join("\n\n", hits.Select(h => h.Doc.NoiDung)));
    }

    private static readonly Regex DongCauHoi = new(@"CÂU HỎI\s*:\s*(.+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DongTomTat = new(@"TÓM TẮT\s*:\s*([\s\S]+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <param name="taoLlm">Tạo client với giới hạn token đầu ra của từng phiên bản; null: chỉ ghi ngữ cảnh (không gọi mô hình).</param>
    public static async Task<int> RunAsync(TravelSnapshot s, Func<int, ILlmClient>? taoLlm, string testset, string thuMuc, string thuMucPrompt,
        IReadOnlySet<string>? chon, int soLan, int nghiMs, CancellationToken ct = default)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(testset));
        var now = DateTime.Parse(doc.RootElement.GetProperty("hom_nay_gia_dinh").GetString()!, CultureInfo.InvariantCulture);
        var cau = doc.RootElement.GetProperty("cau").EnumerateArray()
            .Select(c => new Cau(c.GetProperty("id").GetInt32(), c.GetProperty("muc").GetString()!, c.GetProperty("cau_hoi").GetString()!, c.GetProperty("dap_an").GetString()!)).ToList();
        if (cau.Count != 30) { Console.Error.WriteLine($"Bộ baseline phải có đúng 30 câu, đang có {cau.Count}."); return 1; }

        Directory.CreateDirectory(thuMuc);
        var logPath = Path.Combine(thuMuc, "log.csv");
        var rows = File.Exists(logPath) ? Csv.Read(logPath).Skip(1).Where(r => r.Length == CotLog.Length).ToList() : [];
        void Luu() => Csv.Write(logPath, new[] { CotLog }.Concat(rows));
        var nguCanh = new List<object>();
        var khoNho = new Lazy<RagIndex>(() => new RagIndex(ChiaTheoMuc(s)));
        var khoTo = new Lazy<RagIndex>(() => new RagIndex(CatCung(s)));

        foreach (var (ten, ds) in new[] { ("Cắt cứng", CatCung(s)), ("Chia theo mục", ChiaTheoMuc(s)) })
            Console.WriteLine($"Kho {ten}: {ds.Count} đoạn, trung bình {ds.Average(x => x.NoiDung.Length):0} ký tự, tổng {ds.Sum(x => (long)x.NoiDung.Length)} ký tự.");
        foreach (var v in TatCa.Where(v => chon is null || chon.Contains(v.Ten)))
        {
            if (taoLlm is null && v.TomTat && !v.Sql) { Console.WriteLine($"{v.Ten}: cần mô hình để viết lại câu hỏi, bỏ qua ở chế độ không gọi mô hình."); continue; }
            Console.WriteLine($"{v.Ten}: {v.ThayDoi}");
            var prompt = File.ReadAllText(Path.Combine(thuMucPrompt, v.PromptGon ? "thuc_nghiem_gon.md" : "thuc_nghiem_dai.md"));
            var kho = v.Sql ? null : v.ChiaTheoMuc ? khoNho.Value : khoTo.Value;
            var llm = taoLlm?.Invoke(v.PromptGon ? 800 : 2000);
            for (var lan = 1; lan <= (taoLlm is null ? 1 : soLan); lan++)
            {
                var lanS = lan.ToString(CultureInfo.InvariantCulture);
                bool Co(int q) => rows.Any(r => r[0] == v.Ten && r[1] == q.ToString(CultureInfo.InvariantCulture) && r[7] == lanS);
                // Câu 21-30 là một phiên liên tục: thiếu câu nào thì hỏi lại cả phiên
                var chayKho = !Enumerable.Range(21, 10).All(Co);
                if (chayKho) rows.RemoveAll(r => r[0] == v.Ten && r[7] == lanS && int.Parse(r[1], CultureInfo.InvariantCulture) > 20);

                var lichSu = new List<LlmMessage>(); var tomTat = "";
                foreach (var c in cau)
                {
                    if (c.Id <= 20 ? Co(c.Id) : !chayKho) continue;
                    if (c.Id <= 21) { lichSu = []; tomTat = ""; }
                    var tong = Stopwatch.StartNew();
                    int vao = 0, ra = 0, goi = 0, kyTu = 0; var cauTim = c.CauHoi; var vietLai = ""; string traLoi; double tTim;
                    try
                    {
                        if (v.TomTat && lichSu.Count > 0 && llm is not null)
                        {
                            var luot = string.Join("\n", lichSu.TakeLast(2).Select(m => (m.Role == "user" ? "Khách: " : "Trợ lý: ") + m.Content));
                            var r0 = await llm.CompleteAsync([new("system", PromptVietLai),
                                new("user", $"TÓM TẮT CŨ: {(tomTat == "" ? "(chưa có)" : tomTat)}\nLƯỢT GẦN NHẤT:\n{luot}\nCÂU HỎI MỚI: {c.CauHoi}")], ct);
                            vao += r0.PromptTokens; ra += r0.CompletionTokens; goi++;
                            if (DongCauHoi.Match(r0.Text) is { Success: true } m1) cauTim = vietLai = m1.Groups[1].Value.Trim();
                            if (DongTomTat.Match(r0.Text) is { Success: true } m2) tomTat = m2.Groups[1].Value.Trim();
                            tong.Stop();        // khoảng nghỉ để tránh vượt hạn mức không tính vào thời gian phản hồi
                            await Task.Delay(nghiMs, ct);
                            tong.Start();
                        }

                        var tim = Stopwatch.StartNew();
                        var ctx = NguCanh(v, s, kho!, cauTim, lichSu.Where(m => m.Role == "user").Select(m => m.Content).Reverse().Take(6).ToList(), now);
                        tTim = tim.Elapsed.TotalSeconds;

                        // Phần cố định đặt đầu, phần thay đổi đặt sau (tận dụng prompt caching nếu nhà cung cấp hỗ trợ)
                        var he = prompt + "\n\n# DỮ LIỆU DU LỊCH\n" + ctx + (v.TomTat && tomTat != "" ? "\n\n# TÓM TẮT HỘI THOẠI TRƯỚC ĐÓ\n" + tomTat : "");
                        var msgs = new List<LlmMessage> { new("system", he) };
                        msgs.AddRange(v.TomTat ? lichSu.TakeLast(LuotGiuLai * 2) : lichSu);
                        msgs.Add(new("user", c.CauHoi + (vietLai != "" && vietLai != c.CauHoi ? $"\n(Hiểu đầy đủ: {vietLai})" : "")));
                        kyTu = msgs.Sum(m => m.Content.Length);
                        if (llm is null)
                        {
                            nguCanh.Add(new { version = v.Ten, q_id = c.Id, ky_tu = kyTu, t_tim_kiem_s = Math.Round(tTim, 4), ngu_canh = ctx });
                            traLoi = c.DapAn;       // không gọi mô hình: dùng đáp án chuẩn làm lượt trước cho phiên hội thoại
                        }
                        else
                        {
                            var r1 = await llm.CompleteAsync(msgs, ct);
                            vao += r1.PromptTokens; ra += r1.CompletionTokens; goi++; traLoi = r1.Text;
                        }
                    }
                    catch (LlmException ex)
                    {
                        Luu();
                        Console.Error.WriteLine($"Dừng ở {v.Ten}, lần {lan}, câu {c.Id}: {ex.Message}. Đã lưu {rows.Count} dòng. Chờ một lúc (hoặc hết hạn mức trong ngày) rồi chạy lại đúng lệnh cũ, chương trình tự làm tiếp.");
                        return 2;
                    }
                    var tTong = tong.Elapsed;
                    lichSu.Add(new("user", c.CauHoi)); lichSu.Add(new("assistant", traLoi));
                    if (llm is null) continue;
                    string So(double x) => x.ToString("0.000", CultureInfo.InvariantCulture);
                    rows.Add([v.Ten, c.Id.ToString(CultureInfo.InvariantCulture), vao.ToString(CultureInfo.InvariantCulture), ra.ToString(CultureInfo.InvariantCulture), So(tTim), So(tTong.TotalSeconds),
                        traLoi, lanS, goi.ToString(CultureInfo.InvariantCulture), kyTu.ToString(CultureInfo.InvariantCulture), vietLai]);
                    Luu();
                    Console.WriteLine($"  {v.Ten} lần {lan} câu {c.Id}: vào {vao}, ra {ra}, {So(tTong.TotalSeconds)} s");
                    await Task.Delay(nghiMs, ct);
                }
            }
        }
        if (taoLlm is null)
        {
            var p = Path.Combine(thuMuc, "ngu_canh.json");
            File.WriteAllText(p, JsonSerializer.Serialize(nguCanh, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true }), new UTF8Encoding(false));
            Console.WriteLine($"Đã ghi ngữ cảnh của {nguCanh.Count} lượt hỏi: {p}");
        }
        else Console.WriteLine($"Xong. File log: {logPath} ({rows.Count} dòng).");
        return 0;
    }
}
