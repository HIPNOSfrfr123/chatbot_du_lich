using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>Chọn quán cho từng bữa của lịch trình: gần nơi tham quan của buổi đó, mỗi bữa một quán, đổi món giữa các bữa.</summary>
public static partial class TimQuan
{
    private static readonly ConditionalWeakTable<YeuCau, List<QuanAn>> KhoBuaAn = new();

    private static readonly Regex MonSang = new("^(?:phở|bún|bánh (?:mì|cuốn|canh|căn|bèo|bao|ướt)|xôi|cháo|hủ tiếu|mì quảng|miến|cao lầu)", Rx);
    private static readonly Regex MonNhau = new("lẩu|nướng|nhậu|ốc|hải sản", Rx);
    private static readonly Regex MonVat = new("^(?:chè|kem|bánh tráng(?: nướng)?|bánh ngọt|ăn vặt|sữa chua)$", Rx);
    private static readonly Regex MonNuocNgoai = new("món (?:Nhật|Hàn|Thái|Hoa|Âu)", Rx);
    // Quán bán đồ uống, đồ ngọt, bia hoặc nằm trong khách sạn: không hợp bữa chính
    private static readonly Regex KhongHopBua = new(@" (?:ca phe|cafe|caphe|coffee|kem|ice cream|gelato|tra sua|tra chanh|sinh to|che|sua chua|nuoc ep|an vat|bakery|banh kem|banh ngot|beer|bia|pub|bar|lounge|karaoke|hotel|khach san|homestay|resort|villa|hostel|hoi quan) ", Rx);

    /// <summary>Hàm viết dòng "Bữa ăn" cho một ngày theo các nơi tham quan của ngày đó. Null khi khách không nhắc tới quán, hoặc chỉ hỏi riêng một món.</summary>
    public static Func<IReadOnlyList<(string Buoi, DiaDiem X)>, string>? XepBuaAn(TravelSnapshot s, YeuCau? y, DiemDen d, KhuHoi? khu = null)
    {
        if (y is not { LichTrinh: true, Loai: "quan_an", TenMon: null } || !CoDuLieu(s) || !s.ToaDo.TryGetValue(d.Id, out var o)) return null;
        var m = LayChiMuc(s);
        (double Lat, double Lon) goc = khu is null ? (o.Lat, o.Lon) : (khu.Noi.Lat, khu.Noi.Lon);
        var quans = s.QuanAns.Where(q => q.Loai == "quan_an" && Km(goc.Lat, goc.Lon, q.Lat, q.Lon) < 130).ToList();
        if (quans.Count == 0) return null;
        var tinh = s.TinhThanhs.FirstOrDefault(x => x.DiemDenIds.Contains(d.Id))?.Ten;
        var dacTrung = s.MonAns.Where(x => x.DiemDenId == d.Id).Select(x => MonTheoTen(x.Ten, k => k.Hoi)?.Ten).OfType<string>().ToHashSet();
        var chon = KhoBuaAn.GetOrCreateValue(y);
        var soLan = new Dictionary<string, int>();

        // Điểm càng thấp càng hợp, tính theo km: gần, có địa chỉ rõ, bán món hợp bữa, món đặc trưng, chưa ăn ở bữa trước
        double Diem(QuanAn q, double km, string bua)
        {
            var (mon, ten) = (m.MonCua(q), m.GonTen(q).Ten);
            var diem = km + (q.CoSoNha ? 0 : q.DiaChi is not null ? 0.2 : 0.6) + m.GonTen(q).Tru + (mon.Length > 0 ? 0 : TextUtil.IsBare(q.Ten) && !TenViet.IsMatch(ten) ? 1.5 : 0.8);
            if (MonTay.IsMatch(mon) || MonNuocNgoai.IsMatch(mon)) diem += 3;
            if (mon.Contains("chay") || ten.Contains(" chay ")) diem += 3;
            if (KhongHopBua.IsMatch(ten) || mon.Length > 0 && mon.Split(", ").All(x => MonVat.IsMatch(x))) diem += 2.5;
            if (mon.Length > 0) diem += 0.8 * mon.Split(", ").Max(x => soLan.GetValueOrDefault(x)) - (mon.Split(", ").Any(dacTrung.Contains) ? 0.7 : 0);
            return diem + bua switch { "sáng" => MonSang.IsMatch(mon) ? -0.8 : MonNhau.IsMatch(mon) ? 3 : 1.5, "tối" => MonSang.IsMatch(mon) ? 0.6 : MonNhau.IsMatch(mon) ? -0.3 : 0, _ => MonNhau.IsMatch(mon) ? 0.4 : 0 };
        }
        QuanAn? Tim((double Lat, double Lon) t, double xa, string bua) => quans.Select(q => (Q: q, Km: Km(t.Lat, t.Lon, q.Lat, q.Lon))).Where(x => x.Km <= xa && !chon.Any(c => Gon(c.Ten) == Gon(x.Q.Ten)))
            .OrderBy(x => x.Km).Take(120).OrderBy(x => Diem(x.Q, x.Km, bua)).FirstOrDefault().Q;

        string Bua(string bua, DiaDiem? noi, bool caNgay)
        {
            var t = noi is null ? null : ToaDo(s, noi);
            var ten = noi is null ? "" : TenTimKiem(noi.Ten);
            // Chỉ biết quận, huyện của nơi tham quan thì tìm rộng hơn; đi cả ngày mà chưa rõ vị trí (du thuyền, tour lặn) thì ăn tại chỗ
            var sat = t is { Dung: true } ? Tim((t.Lat, t.Lon), 2.5, bua) : null;
            var q = sat ?? (t is not null && !caNgay ? Tim((t.Lat, t.Lon), 6, bua) : null);
            if (q is null && noi is not null && (caNgay || noi.NgoaiThanh || t is not null && Km(t.Lat, t.Lon, goc.Lat, goc.Lon) > 12)) return $"{bua} ăn tại chỗ (đang đi {ten})";
            q ??= Tim(goc, 6, bua);
            if (q is null) return $"{bua} chưa có quán trong dữ liệu";
            chon.Add(q);
            foreach (var x in m.MonCua(q).Split(", ", StringSplitOptions.RemoveEmptyEntries)) soLan[x] = soLan.GetValueOrDefault(x) + 1;
            return $"{bua} **{q.Ten}** ({DiaChi(q, tinh ?? q.Tinh)})" + (sat is not null ? $", gần {ten}" : "");
        }

        return noi =>
        {
            IEnumerable<DiaDiem> Cua(string buoi) => noi.Where(x => x.Buoi == buoi).Select(x => x.X);
            var caNgay = Cua("Cả ngày").FirstOrDefault();
            // Bữa trưa: cuối buổi sáng hoặc đầu buổi chiều, nơi nào biết rõ vị trí hơn
            var trua = caNgay ?? Cua("Sáng").TakeLast(1).Concat(Cua("Chiều").Take(1)).OrderBy(x => ToaDo(s, x) switch { { Dung: true } => 0, not null => 1, _ => 2 }).FirstOrDefault();
            // Ngày đi quá xa thì tối ăn ở đó, không quay về trung tâm
            var toi = Cua("Tối").FirstOrDefault() ?? noi.Select(x => x.X).TakeLast(1).FirstOrDefault(x => ToaDo(s, x) is { } t && Km(t.Lat, t.Lon, goc.Lat, goc.Lon) > 55);
            string[] bua = [Bua("trưa", trua, caNgay is not null), Bua("tối", toi, false)];
            return "  - Bữa ăn: " + (y.TungBua ? Bua("sáng", null, false) + "; " : "") + string.Join("; ", bua);
        };
    }

    /// <summary>"Bán đảo Sơn Trà và chùa Linh Ứng" → "Bán đảo Sơn Trà".</summary>
    private static string TenTimKiem(string ten) => Regex.Replace(ten, @"\s*\([^()]*\)", "").Split(" và ")[0].Trim();

    private const string CachXepBuaAn = "## BỮA ĂN TRONG LỊCH TRÌNH\n" +
        "Quán đã xếp sẵn ở dòng \"Bữa ăn\" dưới mỗi ngày của LỊCH TRÌNH GỢI Ý, gần nơi tham quan của buổi đó. Ghi đúng quán, đúng bữa, mỗi bữa một dòng đặt đúng chỗ trong ngày: \"- Trưa: ăn trưa ở **Tên quán** (địa chỉ)\". " +
        "Bữa ghi \"ăn tại chỗ\" thì viết là ăn ngay ở nơi đang tham quan; bữa \"chưa có quán trong dữ liệu\" thì mời khách bấm nút tìm quán ở dưới. Không đổi quán, không thêm quán khác. Dữ liệu quán chỉ có tên và địa chỉ: không nói quán ngon, rẻ, nổi tiếng hay giờ mở cửa. Ứng dụng tự gắn link Google Maps vào tên quán.";
}
