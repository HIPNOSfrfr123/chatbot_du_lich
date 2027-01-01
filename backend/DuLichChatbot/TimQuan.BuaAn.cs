using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>Chọn quán cho từng bữa của lịch trình: gần nơi tham quan của buổi đó, mỗi bữa một quán, đổi món giữa các bữa.</summary>
public static partial class TimQuan
{
    private static readonly ConditionalWeakTable<YeuCau, List<QuanAn>> KhoBuaAn = new();

    private static readonly ConditionalWeakTable<YeuCau, List<(string Bua, string Cau)[]>> KhoBuaLich = new();

    private static readonly Regex MonSang = new("^(?:phở|bún(?! đậu| chả(?! cá))|bánh (?:mì|cuốn|canh|căn|bèo|bao|ướt)|xôi|cháo|hủ tiếu|mì quảng|miến|cao lầu)", Rx);
    private static readonly Regex MonNhau = new("lẩu|nướng|nhậu|ốc|hải sản", Rx);
    private static readonly Regex MonVat = new("^(?:chè|kem|bánh tráng(?: nướng)?|bánh ngọt|ăn vặt|sữa chua)$", Rx);
    private static readonly Regex MonNuocNgoai = new("món (?:Nhật|Hàn|Thái|Hoa|Âu)", Rx);
    // Quán bán đồ uống, đồ ngọt, bia hoặc nằm trong khách sạn: không hợp bữa chính
    private static readonly Regex KhongHopBua = new(@" (?:ca phe|cafe|caphe|coffee|kem|ice cream|gelato|tra sua|tra chanh|sinh to|che|sua chua|nuoc ep|an vat|bakery|banh kem|banh ngot|beer|bia|pub|bar|lounge|karaoke|hotel|khach san|homestay|resort|villa|hostel|hoi quan|chao dinh duong) ", Rx);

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
        var buaLich = KhoBuaLich.GetOrCreateValue(y);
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
            // Câu viết sẵn cho từng bữa, SapLich đưa vào câu trả lời
            buaLich.Add([.. bua.Select(x => (Bua: x.Split(' ')[0], Con: x[(x.IndexOf(' ') + 1)..])).Select(x => (x.Bua, x.Con.StartsWith("**") ? $"ăn {x.Bua} ở {x.Con}"
                : x.Con.StartsWith("ăn tại chỗ") ? $"ăn {x.Bua} ngay tại nơi tham quan" : $"ăn {x.Bua} ở quán gần đó, bạn bấm nút tìm quán ở cuối câu trả lời"))]);
            return "  - Bữa ăn: " + string.Join("; ", bua);
        };
    }

    private const RegexOptions RxI = Rx | RegexOptions.IgnoreCase;
    private static readonly Regex DongBuoi = new(@"^(?<thut>[ \t]*)[-*•] +(?<dam>\*\*)?(?:buổi |bữa |ăn )?(?<buoi>sáng|trưa|chiều|tối|cả ngày)(?![\p{L}])(?<dam2>:\*\*)?[:* ]*", RxI);
    private static readonly Regex DongBuaAn = new(@"^(?:dùng |ăn |bữa )(?<bua>sáng|trưa|tối)(?![\p{L}])(?!.*(?:và dạo|sau đó|rồi ))|^(?:dùng bữa|ăn) (?:tại|ở|ngay) ", RxI);
    private static readonly Regex DongTenBua = new(@"^\s*[-*•] +\**(?:các )?(?:bữa ăn|ăn uống)\**:?\**:?\s*$", RxI);
    private static readonly Regex DauNgay = new(@"^[\s#*•-]*ngày (?<so>\d+)(?![\d/])", RxI);
    private static readonly Regex BuoiGiuaDong = new(@"(?<=[:;.,)*] )\**(?<buoi>sáng|trưa|chiều|tối|cả ngày)\**:\**\s+", RxI);
    private static readonly Regex GioCut = new(@"(?<=\d)\. (?=giờ\b)", RxI);
    private static readonly Regex SoGio = new(@"\s*\([^()]*\d giờ[^()]*\)", RxI);

    /// <summary>Sửa lịch trình mô hình viết: mỗi buổi một dòng, bữa ăn lấy đúng quán đã xếp và đặt đúng thứ tự trong ngày. y null khi lịch không kèm quán.</summary>
    public static string SapLich(YeuCau? y, string reply)
    {
        (string Bua, string Cau)[][] bua = y is not null && KhoBuaLich.TryGetValue(y, out var l) ? [.. l] : [];
        var dong = reply.Split('\n').Select(x => GioCut.Replace(x, " ")).ToList();
        // Chỉ nhận "Ngày 1", "Ngày 2"... tăng dần: mục "Bữa sáng" ở cuối có thể ghi lại "Ngày 1: ăn sáng ở..."
        var dau = new List<int>();
        for (var i = 0; i < dong.Count; i++) if (DauNgay.Match(dong[i]) is { Success: true } m && (dau.Count == 0 || m.Groups["so"].Value == (dau.Count + 1).ToString())) dau.Add(i);
        var tenQuan = bua.Length > 0 && KhoBuaAn.TryGetValue(y!, out var chon) ? chon.Select(q => q.Ten).ToList() : [];
        if (dau.Count == 0)
        {
            // Lịch một ngày không ghi "Ngày 1"
            if (bua.Length != 1 || dong.FindIndex(DongBuoi.IsMatch) is not (>= 0 and var i)) return string.Join("\n", dong);
            return string.Join("\n", dong.Take(i).Concat(SapNgay(dong.Skip(i).ToList(), bua[0], 0, tenQuan)));
        }
        // Số ngày viết ra khác số ngày đã xếp: không biết bữa nào của ngày nào nên chỉ tách dòng
        var khop = bua.Length == dau.Count && dau.Select((d, i) => int.Parse(DauNgay.Match(dong[d]).Groups["so"].Value) == i + 1).All(x => x);
        var ra = dong.Take(dau[0]).ToList();
        for (var k = 0; k < dau.Count; k++)
        {
            var ngay = dong.GetRange(dau[k], (k + 1 < dau.Count ? dau[k + 1] : dong.Count) - dau[k]);
            var thut = ngay[0].Length - ngay[0].TrimStart().Length + (Regex.IsMatch(ngay[0], @"^\s*[-*•] ") ? 2 : 0);
            var cat = BuoiGiuaDong.Matches(ngay[0]);
            if (cat.Count >= (khop ? 1 : 2))
            {
                var dauDong = ngay[0];
                ngay[0] = dauDong[..cat[0].Index].TrimEnd();
                ngay.InsertRange(1, cat.Select((m, i) => $"{new string(' ', thut)}- {char.ToUpper(m.Groups["buoi"].Value[0])}{m.Groups["buoi"].Value[1..].ToLowerInvariant()}: "
                    + dauDong[(m.Index + m.Length)..(i + 1 < cat.Count ? cat[i + 1].Index : dauDong.Length)].Trim().TrimEnd(';', ',')));
            }
            ra.Add(ngay[0]);
            ra.AddRange(SapNgay(ngay.Skip(1).ToList(), khop ? bua[k] : [], thut, tenQuan));
        }
        return bua.Length > 0 ? Regex.Replace(string.Join("\n", ra), @"\n{3,}", "\n\n") : string.Join("\n", ra);
    }

    private static List<string> SapNgay(List<string> dong, (string Bua, string Cau)[] bua, int thutChung, List<string> tenQuan)
    {
        string NoiDung(string x) => DongBuoi.Match(x) is { Success: true } m ? x[m.Length..] : x;
        // "Tối: **Tên quán** (địa chỉ)" hoặc "Tối: tìm thêm quán bằng nút..." cũng là bữa ăn
        bool LaQuan(string x) => x.TrimStart('*', ' ') is var t && (t.StartsWith("tìm thêm quán", StringComparison.OrdinalIgnoreCase) || tenQuan.Any(q => t.StartsWith(q, StringComparison.OrdinalIgnoreCase)));
        // Dòng chỉ nói bữa ăn được thay bằng quán đã xếp; dòng "ăn tối ở A và dạo phố" thì giữ nguyên
        var (giu, boCon) = (new List<string>(), -1);
        foreach (var x in dong)
        {
            var thut = x.Length - x.TrimStart().Length;
            if (boCon >= 0 && x.Trim().Length > 0 && thut > boCon) continue;
            boCon = -1;
            if (bua.Length > 0 && DongTenBua.IsMatch(x)) continue;
            if (bua.Length > 0 && DongBuoi.Match(x) is { Success: true } m)
            {
                var ten = (DongBuaAn.Match(NoiDung(x)) is { Success: true } a ? a.Groups["bua"].Success ? a.Groups["bua"].Value : m.Groups["buoi"].Value : Regex.IsMatch(m.Value, "(?:bữa|ăn) ", RxI) || LaQuan(NoiDung(x)) ? m.Groups["buoi"].Value : "").ToLowerInvariant();
                if (bua.Any(b => b.Bua == ten)) { boCon = thut; continue; }
            }
            giu.Add(x);
        }
        var i = giu.FindIndex(DongBuoi.IsMatch);
        if (i < 0)
        {
            if (bua.Length == 0 || dong.Count == giu.Count) return dong;
            return [.. bua.Select(b => $"{new string(' ', thutChung)}- {char.ToUpper(b.Bua[0])}{b.Bua[1..]}: {b.Cau}"), .. giu];
        }
        var mau = DongBuoi.Match(giu[i]);
        var (lui, ds, cuoi) = (mau.Groups["thut"].Length, new List<(double Khoa, List<string> Dong)>(), i);
        while (cuoi < giu.Count && DongBuoi.Match(giu[cuoi]) is { Success: true } n && n.Groups["thut"].Length == lui)
        {
            var nhom = new List<string> { Regex.Replace(giu[cuoi++], $@"; *{n.Groups["buoi"].Value}: ", "; sau đó ", RxI) };
            while (cuoi < giu.Count && giu[cuoi].Trim().Length > 0 && giu[cuoi].Length - giu[cuoi].TrimStart().Length > lui) nhom.Add(giu[cuoi++]);
            // Nơi đi cả ngày được viết lại nguyên văn ở buổi sau: "Chiều: Bà Nà Hills (khoảng 7 giờ)"
            if (ds.Any(x => SoGio.IsMatch(x.Dong[0]) && NoiDung(x.Dong[0]).Trim() == NoiDung(nhom[0]).Trim())) nhom[0] = nhom[0][..n.Length] + "tiếp tục ở " + SoGio.Replace(NoiDung(nhom[0]), "");
            var buoi = n.Groups["buoi"].Value.ToLowerInvariant();
            ds.Add((buoi switch { "trưa" => 2, "chiều" => 3, "tối" => 5, _ => 1 }, nhom));
        }
        foreach (var (b, cau) in bua)
        {
            if (ds.Any(x => Regex.IsMatch(NoiDung(x.Dong[0]), $"^(?:dùng |ăn |bữa ){b}", RxI))) continue;
            var ten = char.ToUpper(b[0]) + b[1..];
            var nhan = mau.Groups["dam2"].Success ? $"**{ten}:**" : mau.Groups["dam"].Success ? $"**{ten}**:" : ten + ":";
            ds.Add((b switch { "sáng" => 0, "trưa" => 2.5, _ => 4 }, [$"{new string(' ', lui)}- {nhan} {cau}"]));
        }
        return [.. giu.Take(i), .. ds.OrderBy(x => x.Khoa).SelectMany(x => x.Dong), .. giu.Skip(cuoi)];
    }

    /// <summary>"Bán đảo Sơn Trà và chùa Linh Ứng" → "Bán đảo Sơn Trà".</summary>
    private static string TenTimKiem(string ten) => Regex.Replace(ten, @"\s*\([^()]*\)", "").Split(" và ")[0].Trim();

    private const string CachXepBuaAn = "## BỮA ĂN TRONG LỊCH TRÌNH\n" +
        "Quán đã xếp sẵn ở dòng \"Bữa ăn\" dưới mỗi ngày của LỊCH TRÌNH GỢI Ý, gần nơi tham quan của buổi đó. Ghi đúng quán, đúng bữa, mỗi bữa một dòng đặt đúng chỗ trong ngày: \"- Trưa: ăn trưa ở **Tên quán** (địa chỉ)\". " +
        "Bữa ghi \"ăn tại chỗ\" thì viết là ăn ngay ở nơi đang tham quan; bữa \"tìm thêm quán bằng nút\" thì mời khách bấm nút tìm quán ở dưới. Không đổi quán, không thêm quán khác. Dữ liệu quán chỉ có tên và địa chỉ: không nói quán ngon, rẻ, nổi tiếng hay giờ mở cửa. Ứng dụng tự gắn link Google Maps vào tên quán.";
}
