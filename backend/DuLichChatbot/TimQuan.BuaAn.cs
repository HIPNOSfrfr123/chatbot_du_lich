using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>Chọn quán cho từng bữa của lịch trình: gần nơi tham quan của buổi đó, mỗi bữa một quán, đổi món giữa các bữa.</summary>
public static partial class TimQuan
{
    private static readonly ConditionalWeakTable<YeuCau, List<QuanAn>> KhoBuaAn = new();

    private static readonly ConditionalWeakTable<YeuCau, List<string>> KhoBuaSang = new();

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
        var buaSang = KhoBuaSang.GetOrCreateValue(y);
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
            if (q is null) return $"{bua} tìm thêm quán bằng nút ở cuối câu trả lời";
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
            string[] bua = [.. y.TungBua ? [Bua("sáng", null, false)] : Array.Empty<string>(), Bua("trưa", trua, caNgay is not null), Bua("tối", toi, false)];
            buaSang.Add(y.TungBua && bua[0].StartsWith("sáng **") ? "ăn sáng ở " + bua[0][5..] : "");
            return "  - Bữa ăn: " + string.Join("; ", bua);
        };
    }

    private static readonly Regex DongBuoi = new(@"^(?<thut>[ \t]*)[-*•] +(?<dam>\*\*)?(?:buổi |bữa |ăn )?(?<buoi>sáng|trưa|chiều|tối|cả ngày)(?![\p{L}])", Rx | RegexOptions.IgnoreCase);
    private static readonly Regex DauNgay = new(@"^[\s#*•-]*ngày (?<so>\d+)(?!\d)", Rx | RegexOptions.IgnoreCase);
    private static readonly Regex GioCut = new(@"(?<=\d)\. (?=giờ\b)", Rx | RegexOptions.IgnoreCase);

    /// <summary>Sửa lịch trình mô hình viết: thêm bữa sáng bị bỏ sót khi khách xin quán từng bữa, xếp bữa ăn đúng thứ tự trong ngày.</summary>
    public static string SapBua(YeuCau y, string reply)
    {
        if (!KhoBuaAn.TryGetValue(y, out _)) return reply;
        var sang = KhoBuaSang.TryGetValue(y, out var l) ? l : [];
        var dong = reply.Split('\n').Select(x => GioCut.Replace(x, " ")).ToList();
        // Từng đoạn là một ngày: đầu dòng "Ngày 1", hoặc cả câu trả lời khi lịch chỉ có một ngày
        var dau = Enumerable.Range(0, dong.Count).Where(i => DauNgay.IsMatch(dong[i])).ToList();
        if (dau.Count == 0) dau.Add(0);
        for (var k = dau.Count - 1; k >= 0; k--)
        {
            var (tu, den) = (dau[k], k + 1 < dau.Count ? dau[k + 1] : dong.Count);
            var so = DauNgay.Match(dong[tu]) is { Success: true } m ? int.Parse(m.Groups["so"].Value) : 1;
            if (so < 1 || so > sang.Count || sang[so - 1].Length == 0) continue;
            if (dong.GetRange(tu, den - tu).Any(x => Regex.IsMatch(x, @"(?:ăn|bữa) sáng", Rx | RegexOptions.IgnoreCase))) continue;
            var dich = dong.FindIndex(tu, den - tu, x => DongBuoi.IsMatch(x));
            if (dich < 0) continue;
            var b = DongBuoi.Match(dong[dich]);
            dong.Insert(dich, b.Groups["thut"].Value + (b.Groups["dam"].Success ? "- **Sáng**: " : "- Sáng: ") + sang[so - 1]);
        }
        var ra = new List<string>();
        for (var i = 0; i < dong.Count;)
        {
            if (DongBuoi.Match(dong[i]) is not { Success: true } m) { ra.Add(dong[i++]); continue; }
            // Các buổi liền nhau cùng mức thụt, dòng con đi theo dòng cha
            var thut = m.Groups["thut"].Length;
            var muc = new List<(int Khoa, List<string> Dong)>();
            while (i < dong.Count && DongBuoi.Match(dong[i]) is { Success: true } n && n.Groups["thut"].Length == thut)
            {
                var nhom = new List<string> { dong[i++] };
                while (i < dong.Count && dong[i].Trim().Length > 0 && dong[i].Length - dong[i].TrimStart().Length > thut) nhom.Add(dong[i++]);
                var an = Regex.IsMatch(nhom[0][n.Length..], @"^[\s:*]*(?:ăn|bữa) sáng", Rx | RegexOptions.IgnoreCase) || Regex.IsMatch(n.Value, "(?:bữa|ăn) sáng", Rx | RegexOptions.IgnoreCase);
                muc.Add((an ? 0 : n.Groups["buoi"].Value.ToLowerInvariant() switch { "trưa" => 2, "chiều" => 3, "tối" => 4, _ => 1 }, nhom));
            }
            ra.AddRange(muc.OrderBy(x => x.Khoa).SelectMany(x => x.Dong));
        }
        return string.Join("\n", // "Chiều: A; Chiều: B" → "Chiều: A; sau đó B"
            ra.Select(x => DongBuoi.Match(x) is { Success: true } m ? Regex.Replace(x, $@"; *{m.Groups["buoi"].Value}: ", "; sau đó ", Rx | RegexOptions.IgnoreCase) : x));
    }

    /// <summary>"Bán đảo Sơn Trà và chùa Linh Ứng" → "Bán đảo Sơn Trà".</summary>
    private static string TenTimKiem(string ten) => Regex.Replace(ten, @"\s*\([^()]*\)", "").Split(" và ")[0].Trim();

    private const string CachXepBuaAn = "## BỮA ĂN TRONG LỊCH TRÌNH\n" +
        "Quán đã xếp sẵn ở dòng \"Bữa ăn\" dưới mỗi ngày của LỊCH TRÌNH GỢI Ý, gần nơi tham quan của buổi đó. Ghi đúng quán, đúng bữa, mỗi bữa một dòng đặt đúng chỗ trong ngày: \"- Trưa: ăn trưa ở **Tên quán** (địa chỉ)\". " +
        "Bữa ghi \"ăn tại chỗ\" thì viết là ăn ngay ở nơi đang tham quan; bữa \"tìm thêm quán bằng nút\" thì mời khách bấm nút tìm quán ở dưới. Không đổi quán, không thêm quán khác. Dữ liệu quán chỉ có tên và địa chỉ: không nói quán ngon, rẻ, nổi tiếng hay giờ mở cửa. Ứng dụng tự gắn link Google Maps vào tên quán.";
}
