using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Khu vực nhỏ hơn một điểm đến (quận, phường, khu đô thị...) trong câu không hỏi quán ăn: "Hà Đông có gì chơi", "khách sạn ở Cầu Giấy",
/// "lên lịch trình 1 ngày quanh đó". Dữ liệu du lịch chia theo điểm đến (Hà Nội), nên tra theo điểm đến gần nhất rồi chọn phần ở gần khu vực đó.
/// </summary>
public static partial class TimQuan
{
    /// <summary>Khu vực khách hỏi. Km: cách trung tâm điểm đến bao xa (đường chim bay).</summary>
    public sealed record KhuHoi(Noi Noi, DiemDen DiemDen, double Km);

    /// <summary>Câu hỏi dùng để tra dữ liệu du lịch: tên khu vực có kèm tên điểm đến, ở cả câu này và các câu trước.</summary>
    public sealed record CauTra(string Text, IReadOnlyList<string> Truoc, KhuHoi? Khu);

    /// <summary>Điểm đến trong nước kèm tọa độ và các khu vực có địa điểm tham quan.</summary>
    private static readonly ConditionalWeakTable<IReadOnlyList<DiemDen>, (DiemDen D, double Lat, double Lon, string Vung)[]> KhoDiemDen = new();

    /// <summary>Điểm đến trong nước ứng với một nơi. Trước hết là điểm đến có địa điểm ở quận, huyện đó ("Củ Chi", "Cần Giờ" thuộc TP. Hồ Chí Minh dù Bình Dương, Vũng Tàu gần hơn), rồi tới nơi gần nhất trong vòng 40 km, cùng tỉnh trước.</summary>
    private static (DiemDen DiemDen, double Km, bool Co)? DiemDenGan(TravelSnapshot s, Noi n)
    {
        var cungTinh = s.TinhThanhs.FirstOrDefault(t => t.Ten == n.Tinh)?.DiemDenIds ?? [];
        var huyen = TextUtil.Normalize(n.Huyen ?? n.Ten);
        var (d, km, co) = KhoDiemDen.GetValue(s.DiemDens, _ => s.DiemDens.Where(d => d.PhamVi == "trong_nuoc" && s.ToaDo.ContainsKey(d.Id))
                .Select(d => (d, s.ToaDo[d.Id].Lat, s.ToaDo[d.Id].Lon, string.Join('|', s.DiaDiems.Where(x => x.DiemDenId == d.Id).Select(x => TextUtil.Normalize(KhuCua(x))).Distinct()))).ToArray())
            .Select(x => (x.D, Km: Km(x.Lat, x.Lon, n.Lat, n.Lon), Co: cungTinh.Contains(x.D.Id) && x.Vung.Contains(huyen))).Where(x => x.Km < (x.Co ? 90 : 40))
            .OrderBy(x => x.Co ? 0 : 1).ThenBy(x => cungTinh.Contains(x.D.Id) ? 0 : 1).ThenBy(x => x.Km).FirstOrDefault();
        return d is null ? null : (d, km, co);
    }

    // "Mình ở Hà Đông muốn đi biển", "từ Cầu Giấy lên Sa Pa": nơi khách đang ở chứ không phải nơi khách hỏi
    private static readonly Regex NoiDangO = new(@" (?:(?:minh|toi|em|nha|dang|song|phat|chung toi|tui|to|gia dinh) (?:dang )?o|tu|nha minh o|xuat phat (?:o|tu)) $", Rx);
    private static readonly Regex TruocKhu = new(@" (?:quanh|gan|canh|o|tai|khu|vuc|dien|ben|trong|quan|huyen|phuong|xa|duong|pho) $", Rx);
    private static readonly Regex HoiTaiKhu = new(@" (?:choi|tham quan|check in|co gi|di dau|lich trinh|len lich|ngay|khach san|homestay|resort|nha nghi|hostel|cho ngu|cho nghi|cho o|luu tru|mua sam|mua gi|o dau|dem) ", Rx);
    private static readonly Regex TuNoiDenNoi = new(@" (?:bao xa|cach|may km|bao nhieu km|den|toi|sang|qua|ve) ", Rx);
    private static readonly Regex DapLai = new(@"^ (?:(?:da|vang|uh|u|ok|oke|okay|cam on|thanks|thank you|tks|hay qua|tuyet|tot|duoc roi|tam biet|bye) ?(?:\w+ ){0,3})$", Rx);

    /// <summary>Đọc khu vực trong câu này (không có thì trong các câu trước) và thêm tên điểm đến vào câu để tra dữ liệu.</summary>
    public static CauTra ChuanBi(TravelSnapshot s, string text, IReadOnlyList<string> truoc, YeuCau? quan = null)
    {
        if (!CoDuLieu(s)) return new(text, truoc, null);
        var bo = LayBoNho(s);
        var cau = bo.Khu(text);
        var cu = truoc.Select(bo.Khu).ToList();
        var khu = cau.Khu ?? (cau.CoNoi || DapLai.IsMatch(TextUtil.Normalize(text)) ? null : cu.FirstOrDefault(x => x.CoNoi).Khu);
        // Câu hỏi quán đã xác định được nơi (kể cả lấy từ câu trước) thì theo nơi đó
        if (!cau.CoNoi && khu is null && quan is { Nois: [var n, ..] } && DiemDenGan(s, n) is var (d, km, _))
            return new(KemTen(text, d), cu.Select(x => x.Text).ToList(), n.Loai == "diem_den" || Gon(n.Ten) == Gon(TenGon(d)) ? null : new(n, d, km));
        return new(cau.Text, cu.Select(x => x.Text).ToList(), khu);
    }

    private static string TenGon(DiemDen d) => Regex.Replace(d.Ten, @"\s*\([^()]*\)", "");
    // Có chữ "tại" ở giữa: "ở Hà Đông (Hà Nội)" bỏ dấu câu đi thì thành "Đông Hà"
    private static string KemTen(string text, DiemDen d) => $"{text} (tại {TenGon(d)})";

    /// <summary>CoNoi: câu có nhắc một nơi nào đó (khu vực hoặc điểm đến).</summary>
    private static (string Text, KhuHoi? Khu, bool CoNoi) DocKhu(BoNho bo, string text)
    {
        var s = bo.S;
        var c = new Cau(text);
        if (c.Tu.Length is 0 or > 60 || SuQuan.IsMatch(c.Norm)) return (text, null, false);
        var noi = TravelRetriever.NeuNoi(s, text);
        (string, KhuHoi?, bool) khong = (text, null, noi.DiemDens.Count > 0 || noi.DiaDiem || noi.Nuoc || noi.Khac);
        if (noi.Khac || noi.DiemDens.Count > 1) return khong;
        var tim = TimNoi(bo, c, text, []);
        // Nhiều nơi cùng tên: lấy nơi duy nhất có địa điểm tham quan trong dữ liệu ("Mỹ Đức" có Chùa Hương)
        var trung = tim.LuaChon.Where(x => x.Loai == "quan_huyen_cu" && DiemDenGan(s, x) is { Co: true }).ToList();
        if (tim.LuaChon.Count > 0 && (trung.Count != 1 || tim.LuaChon.Count(x => x.Loai == "quan_huyen_cu") > 2)) return khong;
        var (n, dau, cuoi) = (tim.Nois.FirstOrDefault() ?? trung.FirstOrDefault(), Array.IndexOf(tim.Dung, true), Array.LastIndexOf(tim.Dung, true));
        if (n is null && noi.DiemDens is [var dd] && !TuNoiDenNoi.IsMatch(c.Norm) && HuyenTheoTenGoi(s, c, dd) is { } h) (n, dau, cuoi) = h;
        if (n is null or { Loai: "diem_den" } || DiemDenGan(s, n) is not var (d, km, _)) return khong;
        // Gõ có dấu ở chỗ khác mà riêng tên này không dấu: "Từ Nga bay sang Việt Nam" không phải Ngã Bảy
        bool KhongDau(int i) => TextUtil.IsBare(c.Mat[i]);
        if (Enumerable.Range(dau, cuoi - dau + 1).All(KhongDau) && !TextUtil.IsBare(n.Ten.ToLowerInvariant().Normalize(NormalizationForm.FormD)) && Enumerable.Range(0, c.Tu.Length).Count(i => !KhongDau(i)) >= 2) return khong;
        // Địa điểm tham quan đã có trong dữ liệu du lịch thì trả lời về nơi đó; chợ, hồ, đường... chỉ là khu vực khi hỏi quanh đó hoặc hỏi có gì ở đó
        if (noi.DiaDiem && n.Loai != "quan_huyen_cu") return khong;
        if (n.Loai is "dia_danh" or "duong" && !TruocKhu.IsMatch(" " + string.Join(' ', c.Tu[..dau]) + " ") && !HoiTaiKhu.IsMatch(c.Norm)) return khong;
        // Hai nơi cách rời nhau trong câu hỏi đường đi: không phải hỏi về riêng một nơi
        var haiNoi = Enumerable.Range(dau, cuoi - dau).Count(i => tim.Dung[i] && !tim.Dung[i + 1]) > 0 && TuNoiDenNoi.IsMatch(c.Norm);
        KhuHoi? khu = haiNoi ? null : new(n, d, km);
        if (noi.DiemDens.Count > 0) return (text, noi.DiemDens[0].Id == d.Id && !HoiCaDiemDen(s, c, d, dau, cuoi) ? khu : null, true);
        var ten = TenGon(d);
        // Nơi đang ở, hoặc tên có lẫn tên nước ("Mộ Lao"), thì thay hẳn bằng tên điểm đến
        if (!haiNoi && (noi.Nuoc || NoiDangO.IsMatch(" " + string.Join(' ', c.Tu[..dau]) + " ")))
            return ((Regex.Replace(string.Join(' ', c.Mat[..dau]).Normalize(NormalizationForm.FormC), @"(?:^|(?<= ))(?:gần|gan|quanh|cạnh|canh)$", "ở") + $" {ten} " + string.Join(' ', c.Mat[(cuoi + 1)..])).Trim().Normalize(NormalizationForm.FormC), khu, true);
        return noi.Nuoc ? khong : (KemTen(text, d), khu, true);
    }

    /// <summary>Tên gọi khác của điểm đến mà cũng là một quận, huyện ở xa trung tâm: "Ba Vì" (Hà Nội), "Đồ Sơn" (Hải Phòng), "Sa Đéc" (Đồng Tháp). Nhắc hai huyện trở lên ("Đồng Văn, Mèo Vạc") là hỏi cả chuyến.</summary>
    private static (Noi Noi, int Dau, int Cuoi)? HuyenTheoTenGoi(TravelSnapshot s, Cau c, DiemDen d)
    {
        if (!s.ToaDo.TryGetValue(d.Id, out var o)) return null;
        var (m, tinh) = (LayChiMuc(s), s.TinhThanhs.SelectMany(t => t.GomTinhCu.Append(t.Ten)).Select(Gon).ToHashSet());
        var ds = s.TenGois.Where(t => t.DiemDenId == d.Id && !tinh.Contains(Gon(t.CachGoi)) && !Gon(d.Ten).Contains(Gon(t.CachGoi)) && m.Khu.ContainsKey(Gon(t.CachGoi))).DistinctBy(t => Gon(t.CachGoi)).SelectMany(t => c.ViTriTen(t.CachGoi).Take(1).Select(i => (
            Noi: m.Khu[Gon(t.CachGoi)].Select(k => k.Noi).FirstOrDefault(n => n.Loai == "quan_huyen_cu" && Km(n.Lat, n.Lon, o.Lat, o.Lon) is > 3 and < 90 && s.TinhThanhs.Any(x => x.Ten == n.Tinh && x.DiemDenIds.Contains(d.Id))),
            Dau: i, Cuoi: i + Gon(t.CachGoi).Count(' '.Equals)))).Where(x => x.Noi is not null).ToList();
        return ds is [var x] ? (x.Noi!, x.Dau, x.Cuoi) : null;
    }

    /// <summary>"Lịch 3 ngày Hà Giang, ghé Đồng Văn": hỏi cả điểm đến, khu vực chỉ là một chỗ trong đó. "Khách sạn ở Hà Đông Hà Nội", "Hà Nội khu Cầu Giấy" mới là hỏi riêng khu vực.</summary>
    private static bool HoiCaDiemDen(TravelSnapshot s, Cau c, DiemDen d, int dau, int cuoi) =>
        s.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => t.CachGoi).Append(TenGon(d)).DistinctBy(Gon).SelectMany(t => c.ViTriTen(t).Select(i => (Dau: i, Cuoi: i + Gon(t).Count(' '.Equals)))).Where(x => x.Cuoi < dau || x.Dau > cuoi)
            .Any(x => x.Dau > cuoi ? x.Dau - cuoi > 2 : dau - x.Cuoi > 4 || !TruocKhu.IsMatch(" " + string.Join(' ', c.Tu[(x.Cuoi + 1)..dau]) + " ") && (dau - x.Cuoi > 1 || LichTrinhRx.IsMatch(c.Norm)));

    // ---------- Địa điểm tham quan quanh khu vực ----------
    /// <summary>Vị trí một địa điểm tham quan. Dung: tọa độ của chính nơi đó, không phải của quận, huyện. Quan: quận, huyện ghi ở cột khu vực. Noi: nơi cho tọa độ này.</summary>
    private sealed record ViTriDiaDiem(double Lat, double Lon, bool Dung, string? Quan, Noi? Noi = null);
    private static readonly ConditionalWeakTable<IReadOnlyList<DiaDiem>, ConcurrentDictionary<int, ViTriDiaDiem?>> KhoToaDo = new();

    /// <summary>
    /// Bảng địa điểm tham quan không có tọa độ: lấy của nơi cùng tên trong bảng khu vực (chợ, hồ, chùa...), không có thì lấy của quận, huyện ghi ở cột khu vực.
    /// Địa điểm ghi "Trung tâm" lấy tọa độ điểm đến; không suy ra được thì null.
    /// </summary>
    private static ViTriDiaDiem? ToaDo(TravelSnapshot s, DiaDiem x) => KhoToaDo.GetValue(s.DiaDiems, _ => new()).GetOrAdd(x.Id, _ =>
    {
        if (!s.ToaDo.TryGetValue(x.DiemDenId, out var o)) return null;
        var m = LayChiMuc(s);
        Noi? Tim(string ten, bool khu, (double Lat, double Lon) tam, double xa) => m.Khu.TryGetValue(Gon(ten), out var ds)
            ? ds.Select(k => k.Noi).Where(n => khu == n.Loai is "quan_huyen_cu" or "phuong_xa" or "phuong_xa_cu" && Km(n.Lat, n.Lon, tam.Lat, tam.Lon) < xa).OrderBy(n => n.Loai == "quan_huyen_cu" ? 0 : 1).ThenBy(n => Km(n.Lat, n.Lon, tam.Lat, tam.Lon)).FirstOrDefault() : null;
        var vung = KhuCua(x).Split([", ", " - ", " – "], StringSplitOptions.TrimEntries).Select(t => Tim(Regex.Replace(t, @"^(?:quận|huyện|thị xã|phường|xã|thị trấn|TP\.?|thành phố)\s+(?!\d)", "", RegexOptions.IgnoreCase), true, o, 120)).FirstOrDefault(n => n is not null);
        // Nơi cùng tên phải ở gần quận, huyện đã ghi, lấy nơi gần nhất: có chùa Linh Ứng ở cả Sơn Trà và Ngũ Hành Sơn. Huyện miền núi rộng, điểm có thể cách trung tâm huyện vài chục km
        var (tam, xa) = vung is null ? (o, x.NgoaiThanh ? 150 : 35) : ((vung.Lat, vung.Lon), x.NgoaiThanh ? 45 : 20);
        var dung = TenDiem(x).Select(t => Tim(t, false, tam, xa)).FirstOrDefault(n => n is not null) ?? (Tim(TenDiem(x).First(), true, tam, xa) is { Loai: not "quan_huyen_cu" } xaCungTen ? xaCungTen : null);
        return (dung ?? vung ?? Tim(TenDiem(x).First(), true, tam, xa)) is { } n ? new(n.Lat, n.Lon, dung is not null, vung?.Huyen ?? vung?.Ten, n) : Gon(x.KhuVuc).StartsWith("trung tam") ? new(o.Lat, o.Lon, false, null) : null;
    });

    private static readonly ConditionalWeakTable<IReadOnlyList<DiaDiem>, List<(DiaDiem X, string Ten, string Goi)>> KhoTenDiem = new();

    private static List<(DiaDiem X, string Ten, string Goi)> TenCacDiem(TravelSnapshot s) =>
        KhoTenDiem.GetValue(s.DiaDiems, d => d.SelectMany(x => TenDiem(x).Select(t => (X: x, Ten: Gon(t), Goi: t))).Where(t => t.Ten.Contains(' ')).OrderByDescending(t => t.Ten.Length).ToList());

    /// <summary>Nơi này là một điểm tham quan trong dữ liệu du lịch.</summary>
    private static bool LaDiemThamQuan(TravelSnapshot s, Noi n) =>
        n.Loai == "dia_danh" && Gon(n.Ten) is var ten && TenCacDiem(s).Any(t => t.Ten == ten && ToaDo(s, t.X) is { Dung: true } v && Km(v.Lat, v.Lon, n.Lat, n.Lon) < 3);

    /// <summary>
    /// Điểm tham quan khách nêu đủ tên: "quanh đền Gióng", "gần đảo Ti Tốp". Chưa có tọa độ riêng (Dung = false) thì Noi là quận, huyện của điểm đó;
    /// không rõ quận, huyện thì là cả điểm đến.
    /// </summary>
    private static (Noi Noi, bool Dung, string Ten, string Goi)? DiemTrongCau(TravelSnapshot s, Cau c, IReadOnlyList<DiemDen> diemDens)
    {
        var ds = TenCacDiem(s);
        var (_, ten, goi) = ds.FirstOrDefault(t => TextUtil.HasPhrase(c.Norm, t.Ten));
        if (ten is null) return null;
        var (x, v) = ds.Where(t => t.Ten == ten).Select(t => (t.X, V: ToaDo(s, t.X))).OrderBy(t => diemDens.Any(d => d.Id == t.X.DiemDenId) ? 0 : 1).ThenBy(t => t.V?.Dung == true ? 0 : 1).First();
        var noi = v?.Noi ?? (v is not null || !x.NgoaiThanh ? s.DiemDens.FirstOrDefault(d => d.Id == x.DiemDenId) is { } d ? CaVung(s, LayChiMuc(s), d) : null : null);
        return noi is null ? null : (noi, v?.Dung == true, ten, goi);
    }

    /// <summary>"Đền Gióng (đền Sóc)" → "Đền Gióng", "đền Sóc".</summary>
    private static IEnumerable<string> TenDiem(DiaDiem x) => Regex.Replace(x.Ten, @"\s*\([^()]*\)", "") is var ten ? new[] { ten }.Concat(Regex.Matches(x.Ten, @"\(([^()]*)\)").Select(m => m.Groups[1].Value)).Concat(Regex.Split(ten, @" và |, | – ")).Where(t => t.Length > 3).Distinct() : [];

    /// <summary>"Hà Đông (cách khoảng 10 km)" → "Hà Đông".</summary>
    private static string KhuCua(DiaDiem x) => Regex.Replace(x.KhuVuc, @"\s*\([^()]*\)", "").Trim();

    private static readonly Regex SoKm = new(@"khoảng (\d+) km", Rx);

    /// <summary>Địa điểm của điểm đến xếp theo khoảng cách tới khu vực. Trong: nằm ngay trong khu vực.</summary>
    private static List<(DiaDiem X, double Km, bool Trong)> DiaDiemQuanh(TravelSnapshot s, KhuHoi k)
    {
        var laQuan = k.Noi.Loai == "quan_huyen_cu";
        var ten = TextUtil.Normalize(laQuan ? k.Noi.Ten : k.Noi.TenGoi);
        // Chỉ biết quận, huyện thì điểm đó có thể xa hơn trung tâm huyện: đối chiếu với số km tới trung tâm điểm đến ghi ở cột khu vực
        double Cach(DiaDiem x, ViTriDiaDiem t) => Km(t.Lat, t.Lon, k.Noi.Lat, k.Noi.Lon) is var km && t.Dung || !(SoKm.Match(x.KhuVuc) is { Success: true } m) ? km
            : Math.Max(km, double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 1.25 - k.Km);
        return s.DiaDiems.Where(x => x.DiemDenId == k.DiemDen.Id).Select(x => (X: x, T: ToaDo(s, x))).Where(x => x.T is not null).Select(x => (x.X, Km: Cach(x.X, x.T!), T: x.T!))
            .Select(x => (x.X, x.Km, Trong: TextUtil.Normalize(KhuCua(x.X)).Contains(ten) || x.T.Dung && x.Km < (laQuan ? 2.5 : 1.5) && (!laQuan || x.T.Quan is null || x.T.Quan == k.Noi.Ten))).OrderBy(x => x.Trong ? 0 : 1).ThenBy(x => x.Km).ToList();
    }

    // ---------- Dữ liệu đưa cho mô hình ----------
    private const int SoNoiGan = 6;

    /// <summary>Địa điểm nên nêu khi khách hỏi khu vực này: nơi ngay khu vực, rồi vài nơi gần nhất.</summary>
    public static List<DiaDiem> DiaDiemKhu(TravelSnapshot s, KhuHoi k) => DiaDiemQuanh(s, k) is var quanh ? [.. quanh.Where(x => x.Trong).Take(10).Select(x => x.X), .. quanh.Where(x => !x.Trong && x.Km < 30).Take(SoNoiGan).Select(x => x.X)] : [];

    /// <summary>Lịch trình quanh một khu vực: nơi ngay khu vực đó trước, rồi tới nơi gần nhất; ít nơi thì lịch nhẹ chứ không kéo sang chỗ xa.</summary>
    public static List<string> LichQuanh(TravelSnapshot s, KhuHoi k, int soNgay, double gioMoiNgay, Func<IReadOnlyList<(string Buoi, DiaDiem X)>, string>? buaAn = null)
    {
        var quanh = DiaDiemQuanh(s, k).Where(x => x.X.Gio <= 12 && (x.Trong || x.Km < 30 && x.X.Gio <= 5 && x.X.Buoi != "ca_ngay")).ToList();
        if (quanh.Where(x => x.Trong && x.X.Buoi != "toi").Sum(x => x.X.Gio) < 5 * soNgay) gioMoiNgay = Math.Min(gioMoiNgay, 5.5);
        var chon = new List<DiaDiem>();
        double ngay = 0, toi = 0;
        foreach (var (x, km, trong) in quanh.OrderBy(x => x.Trong ? x.X.UuTien - 10 : 0).ThenBy(x => x.Km + (x.X.UuTien - 1) * 0.5))
        {
            var gio = x.Buoi == "ca_ngay" ? Math.Max(x.Gio, gioMoiNgay) : x.Gio;   // nơi đi cả ngày thì ngày đó không xếp thêm
            if (x.Buoi == "toi" ? toi + gio > 3 * soNgay || !trong && km > 5 : ngay + gio > gioMoiNgay * soNgay) continue;
            if (x.Buoi == "toi") toi += gio; else ngay += gio;
            // Nơi ngay khu vực đi trước vào buổi sáng, nơi xa hơn đi sau, đỡ phải quay đi quay lại
            chon.Add(x with { UuTien = trong ? 1 : 2, NgoaiThanh = false, Buoi = trong && x.Buoi is not ("toi" or "ca_ngay" or "chieu") ? "sang" : x.Buoi });
        }
        // Phần trong ngoặc của mỗi ngày (loại ngày, khu vực) ở đây đã rõ từ câu hỏi
        return ItineraryBuilder.Build(chon, soNgay, gioMoiNgay, buaAn).Select(l => NgoacNgay.Replace(l, "$1: ")).ToList();
    }

    /// <summary>Quán để điền vào bữa ăn khi khách xin lịch trình quanh một khu vực mà không nhắc tới quán.</summary>
    public static YeuCau? QuanChoLich(string text, KhuHoi? k) => k is null || !LichTrinhRx.IsMatch(TextUtil.Normalize(text)) ? null
        : new("quan_an", null, "quán ăn") { Nois = [k.Noi], KemMoHinh = true, LichTrinh = true };

    private static readonly Regex NgoacNgay = new(@"^(- Ngày \d+) \((?:[^()]|\([^()]*\))*\): ", Rx);

    private static readonly Regex HoiChoNgu = new(@" (?:khach san|homestay|resort|nha nghi|hostel|cho ngu|cho nghi|cho o|luu tru|phong nghi|nghi dem|qua dem|ngu lai|hotels?) ", Rx);
    private static readonly Regex HoiMuaSam = new(@" (?:mua sam|sieu thi|trung tam thuong mai|mua qua|mua gi|shopping|di cho) ", Rx);

    /// <summary>"ở Hà Đông", "quanh Hồ Gươm", "trên đường Tô Hiệu".</summary>
    private static string O(Noi n) => (n.LaDuong ? "trên " : n.Loai is "khu" or "dia_danh" ? "quanh " : "ở ") + n.TenGoi;

    /// <summary>Nút tìm trên Google Maps đúng việc khách hỏi ở khu vực đó: khách sạn, mua sắm, chỗ chơi.</summary>
    public static SourceLink NutKhu(KhuHoi k, string text)
    {
        var norm = TextUtil.Normalize(text);
        var viec = HoiChoNgu.IsMatch(norm) ? "khách sạn" : HoiMuaSam.IsMatch(norm) ? "chỗ mua sắm" : "địa điểm tham quan";
        return GoogleMaps.Nut($"{HoaDau(viec)} {O(k.Noi)}", $"{viec} {O(k.Noi)[..O(k.Noi).IndexOf(' ')]} {k.Noi.TenDayDu}");
    }

    /// <summary>Nút tìm trên Google Maps thêm vào cuối câu trả lời của mô hình, cho phần dữ liệu không có đủ: quán, khách sạn, chỗ chơi ở nơi khách hỏi.</summary>
    public static List<SourceLink> NutThem(TravelSnapshot s, string text, YeuCau? quan, CauTra tra)
    {
        var norm = TextUtil.Normalize(text);
        var nut = quan?.Nois.Take(2).Select(n => GoogleMaps.Nut($"Tìm thêm {quan.LoiTim} {O(n)}", $"{quan.LoiTim} {O(n)[..O(n).IndexOf(' ')]} {n.TenDayDu}")).ToList() ?? [];
        // Lịch trình có bữa ăn mà câu hỏi không gắn quán với nơi nào: "lịch trình 1 ngày ở Mỹ Đức, ăn gì"
        if (quan is { LichTrinh: true } && nut.Count == 0)
        {
            if (tra.Khu is { } kk) nut.Add(GoogleMaps.Nut($"Tìm thêm {quan.LoiTim} {O(kk.Noi)}", $"{quan.LoiTim} {O(kk.Noi)[..O(kk.Noi).IndexOf(' ')]} {kk.Noi.TenDayDu}"));
            else if (TravelRetriever.DetectDestinations(s, tra.Text, [.. tra.Truoc]) is { Count: 1 } ds) nut.Add(GoogleMaps.Nut($"Tìm thêm {quan.LoiTim} ở {TenGon(ds[0])}", $"{quan.LoiTim} ở {TenGon(ds[0])}, {ds[0].QuocGia}"));
        }
        if (tra.Khu is { } k && (quan is null || HoiChoNgu.IsMatch(norm) || HoiMuaSam.IsMatch(norm))) nut.Add(NutKhu(k, text));
        // "Nhà hàng ở Tokyo": dữ liệu quán chỉ có trong nước
        else if (quan is null && CoDuLieu(s) && HoiCho.IsMatch(norm) && new Cau(text) is { Tu.Length: > 0 and <= 30 } c && DocQuan(c, new bool[c.Tu.Length]) is { } q && TravelRetriever.DetectDestinations(s, text, []) is [var d])
            nut.Add(GoogleMaps.Nut($"Tìm {q.LoiTim} ở {TenGon(d)}", $"{q.LoiTim} ở {TenGon(d)}, {d.QuocGia}"));
        return nut;
    }

    /// <summary>Phần dữ liệu về khu vực khách hỏi, đặt trước dữ liệu của điểm đến.</summary>
    public static string NguCanhKhu(TravelSnapshot s, KhuHoi k, string text, bool lichTrinh)
    {
        var (ten, diemDen) = (k.Noi.TenGoi, k.DiemDen.Ten);
        var quanh = DiaDiemQuanh(s, k);
        var trong = quanh.Where(x => x.Trong).ToList();
        var gan = quanh.Where(x => !x.Trong && x.Km < 30).Take(SoNoiGan).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"## KHU VỰC KHÁCH HỎI: {k.Noi.TenDayDu}" + (k.Km >= 3 ? $" (cách trung tâm {diemDen} khoảng {k.Km:0} km đường chim bay)" : ""));
        sb.AppendLine($"- Khách hỏi riêng khu vực này: trả lời cho {ten} trước, không trả lời chung cho cả {diemDen}.");
        sb.AppendLine(trong.Count > 0 ? $"- Địa điểm tham quan ngay khu vực này: {string.Join(", ", trong.Take(10).Select(x => x.X.Ten))}." : "- Ngay khu vực này dữ liệu chưa ghi nhận địa điểm tham quan nào: nói rõ điều đó rồi gợi ý nơi gần.");
        if (gan.Count > 0) sb.AppendLine($"- Nơi gần {ten} nhất (số km đường chim bay, gần đúng): {string.Join(", ", gan.Select(x => $"{x.X.Ten} ({Math.Max(1, Math.Round(x.Km)):0} km)"))}. Nhắc nơi nào thì nói nơi đó cách {ten} bao xa.");
        if (lichTrinh) sb.AppendLine($"- Lịch trình: theo đúng mục LỊCH TRÌNH GỢI Ý QUANH {ten.ToUpper(CultureInfo.GetCultureInfo("vi-VN"))}, không thêm nơi khác của {diemDen}; buổi trống và buổi tối thì ăn uống, dạo quanh {ten}.");
        if (HoiChoNgu.IsMatch(TextUtil.Normalize(text)))
            sb.AppendLine(CoSoTrongKhu(s, k).Where(x => x.Loai == "luu_tru").Select(x => x.Ten).Take(8).ToList() is { Count: > 0 } ks
                ? $"- Chỗ ngủ trong dữ liệu nằm ở khu vực này: {string.Join(", ", ks)}. Nêu những nơi này trước, chi tiết ở mục CƠ SỞ THAM KHẢO; nơi khác thì nói rõ là ở khu khác."
                : $"- Chỗ ngủ: dữ liệu chưa có tên khách sạn, nhà nghỉ nào ở {ten}. Nói rõ điều này ngay câu đầu, mời khách bấm nút \"Khách sạn {O(k.Noi)}\" ở dưới để xem trên Google Maps, rồi gợi ý 1 đến 2 khu ở mục \"Khu vực lưu trú\" của {diemDen}. Không nói về chỗ chơi.");
        return sb.ToString();
    }

    private static readonly ConditionalWeakTable<IReadOnlyList<CoSo>, ConcurrentDictionary<int, List<QuanAn>?>> KhoDuongCoSo = new();

    /// <summary>Cơ sở Wikivoyage nằm trong khu vực, theo tên quận ghi trong địa chỉ hoặc theo tên đường (đối chiếu với các quán đã có tọa độ trên đường đó).</summary>
    public static List<CoSo> CoSoTrongKhu(TravelSnapshot s, KhuHoi k)
    {
        var m = LayChiMuc(s);
        var laQuan = k.Noi.Loai == "quan_huyen_cu";
        var so = Regex.Match(k.Noi.Ten, @"^(?:Quận|Phường) (\d+)$");
        var ten = so.Success ? new Regex($@" (?:quan|q|district|dist|d) ?{so.Groups[1].Value} ") : new Regex(" " + Regex.Escape(Gon(k.Noi.Ten)) + " ");
        return s.CoSos.Where(x => x.DiemDenId == k.DiemDen.Id && (x.DiaChi is not null || x.KhuVuc is not null)).Where(x =>
        {
            if (ten.IsMatch(TextUtil.Normalize(x.KhuVuc + " , " + x.DiaChi))) return true;
            var duong = KhoDuongCoSo.GetValue(s.CoSos, _ => new()).GetOrAdd(x.Id, _ => DuongCua(s, m, x));
            return duong is not null && (laQuan ? duong.Count(q => q.QuanHuyenCu == k.Noi.Ten) * 2 > duong.Count : Km(duong.Average(q => q.Lat), duong.Average(q => q.Lon), k.Noi.Lat, k.Noi.Lon) < 1.5);
        }).ToList();
    }

    /// <summary>Các quán đã có tọa độ trên con đường ghi trong địa chỉ của cơ sở: "79A Pho Tran Hung Dao" → đường Trần Hưng Đạo ở Hà Nội.</summary>
    private static List<QuanAn>? DuongCua(TravelSnapshot s, ChiMuc m, CoSo x)
    {
        if (x.DiaChi is null || !s.ToaDo.TryGetValue(x.DiemDenId, out var o)) return null;
        var tu = Gon(x.DiaChi).Split(' ');
        for (var so = Math.Min(5, tu.Length); so >= 2; so--)
            for (var i = 0; i + so <= tu.Length; i++)
                if (m.Duong.TryGetValue(string.Join(' ', tu, i, so), out var ds) && !m.TinhVaDiemDen.Contains(string.Join(' ', tu, i, so)) && ds.Select(d => d.Q).Where(q => Km(q.Lat, q.Lon, o.Lat, o.Lon) < 15).ToList() is { Count: > 0 } gan) return gan;
        return null;
    }

    /// <summary>Bệnh viện đa khoa gần khu vực nhất (tên và tọa độ trong bảng khu vực), dùng thêm cho danh sách bệnh viện của điểm đến.</summary>
    public static List<HoTro> BenhVienGan(TravelSnapshot s, KhuHoi k) => s.KhuVucs.Where(x => x.Loai == "dia_danh" && x.Ten.StartsWith("Bệnh viện Đa khoa", StringComparison.OrdinalIgnoreCase) && !x.Ten.Contains("cổ truyền", StringComparison.OrdinalIgnoreCase))
        .Select(x => (X: x, Km: Km(x.Lat, x.Lon, k.Noi.Lat, k.Noi.Lon))).Where(x => x.Km < 6).OrderBy(x => x.Km).DistinctBy(x => Math.Round(x.Km, 1)).Take(2)
        .Select(x => new HoTro(-x.X.Id, "benh_vien", k.DiemDen.Id, "Việt Nam", null, x.X.Ten, null, null, null, null, x.X.Lat, x.X.Lon, x.Km, s.SoKhanCaps.FirstOrDefault()?.NgayKiemTra ?? "", 8, "https://www.openstreetmap.org")).ToList();
}
