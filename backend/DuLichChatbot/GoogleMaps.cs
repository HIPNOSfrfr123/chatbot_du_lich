using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Nút mở Google Maps cho những nơi được nhắc trong câu trả lời. Chỉ dùng Maps URLs (đường dẫn công khai, không cần key, không tính phí,
/// https://developers.google.com/maps/documentation/urls/get-started). Giờ mở cửa, đánh giá, ảnh khách xem ngay trên Google Maps:
/// Places API và các dịch vụ trả phí khác của Google Maps Platform không cho phân phối ứng dụng tại Việt Nam
/// (https://cloud.google.com/maps-platform/terms/maps-prohibited-territories), nên chatbot không gọi và không lưu dữ liệu của Google.
/// </summary>
public static class GoogleMaps
{
    public const string GiayPhep = "Google Maps";
    private const int ToiDa = 24;

    public static string Tim(string noi) => "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(noi);

    public static string BoNgoac(string s) => Regex.Replace(s, @"\s*\([^()]*\)", "").Trim();

    public static SourceLink Nut(string ten, string noi) => new(ten, Tim(noi), GiayPhep, "") { BanDo = noi };

    /// <summary>
    /// Quán ăn có tọa độ. Có số nhà thì mở bằng tên và địa chỉ (ra đúng trang của quán trên Google Maps); không có số nhà thì tìm theo tên hay lạc sang quán khác
    /// nên ghim thẳng tọa độ. Ghim luôn là link tọa độ, dùng khi Google Maps không có quán đó.
    /// </summary>
    public static SourceLink NutQuan(QuanAn q)
    {
        var toaDo = ToaDo(q.Lat, q.Lon);
        var noi = q.CoSoNha && q.DiaChi is not null ? $"{q.Ten}, {q.DiaChi}, {q.PhuongXa}, {q.Tinh}" : toaDo;
        return new(q.Ten, Tim(noi), GiayPhep, "") { BanDo = noi, Ghim = Tim(toaDo) };
    }

    /// <summary>Nơi trợ giúp: tên bản địa dễ tìm hơn ở nước ngoài; địa chỉ "gần đường..." chỉ là ước chừng nên không đưa vào ô tìm.</summary>
    public static SourceLink NutHoTro(HoTro h, TravelSnapshot s)
    {
        var ten = h.TenBanDia ?? BoNgoac(h.Ten);
        var noi = s.DiemDens.FirstOrDefault(d => d.Id == h.DiemDenId);
        var phan = new List<string> { ten };
        if (h.DiaChi is { } dc && !dc.StartsWith("gần ")) phan.Add(BoNgoac(dc));
        var nut = Nut(BoNgoac(h.Ten), Ghep(phan, noi, h.QuocGia));
        return h is { ViDo: { } lat, KinhDo: { } lon } ? nut with { Ghim = Tim(ToaDo(lat, lon)) } : nut;
    }

    private static string ToaDo(double lat, double lon) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{lat:0.#####},{lon:0.#####}");

    // Không lặp tên nơi khi tên hoặc địa chỉ đã có sẵn
    private static string Ghep(List<string> phan, DiemDen? d, string quocGia)
    {
        foreach (var x in new[] { d is null ? null : BoNgoac(d.Ten), BoNgoac(quocGia) })
            if (x is not null && !(phan.Count > 1 && phan[1].Contains(x, StringComparison.OrdinalIgnoreCase)) && !phan.Contains(x)) phan.Add(x);
        return string.Join(", ", phan);
    }

    /// <summary>Tìm quanh vị trí hiện tại của khách (Google Maps tự dùng định vị trên máy khách, chatbot không biết vị trí này).</summary>
    public static SourceLink QuanhDay(string loai, bool nuocNgoai) => loai == "benh_vien"
        ? Nut("Bệnh viện gần chỗ bạn", nuocNgoai ? "hospital near me" : "bệnh viện gần đây")
        : Nut(nuocNgoai ? "Đồn cảnh sát gần chỗ bạn" : "Công an gần chỗ bạn", nuocNgoai ? "police station near me" : "công an phường gần đây");

    private static readonly string[] HoiBanDo = { "ban do", "google map", "google maps", "chi duong", "duong di", "map" };

    /// <summary>Khách xin bản đồ mà câu trả lời không nhắc lại tên nơi: lấy các nơi của câu trả lời trước, không có thì mở cả điểm đến.</summary>
    public static List<SourceLink> NutsTheoLuot(string hoi, string reply, string? traLoiTruoc, TravelSnapshot s, IReadOnlyCollection<int> usedIds)
    {
        var nuts = Nuts(reply, s, usedIds);
        var norm = TextUtil.Normalize(hoi);
        if (nuts.Count > 0 || !reply.Contains("Google Maps", StringComparison.OrdinalIgnoreCase) && !HoiBanDo.Any(k => TextUtil.HasPhrase(norm, k))) return nuts;
        if (traLoiTruoc is not null) nuts = Nuts(traLoiTruoc, s, usedIds);
        return nuts.Count > 0 ? nuts : s.DiemDens.Where(d => usedIds.Contains(d.Id)).Take(3).Select(d => Nut(BoNgoac(d.Ten), Ghep([BoNgoac(d.Ten)], null, d.QuocGia))).ToList();
    }

    /// <summary>Địa điểm, quán, khách sạn của các điểm đến đã dùng, xếp theo thứ tự xuất hiện trong câu trả lời.</summary>
    public static List<SourceLink> Nuts(string reply, TravelSnapshot s, IReadOnlyCollection<int> usedIds)
    {
        var text = SourceAttribution.BoDongNguon(reply).Normalize(NormalizationForm.FormC);
        var thay = new List<(int Pos, int Len, string Ten, DiemDen D, string? DiaChi)>();
        foreach (var d in s.DiemDens.Where(d => usedIds.Contains(d.Id)))
        {
            foreach (var x in s.DiaDiems.Where(x => x.DiemDenId == d.Id)) Them(TenTim(x.Ten), d);
            foreach (var x in s.CoSos.Where(x => x.DiemDenId == d.Id && x.Ten.Length >= 6)) Them([BoNgoac(x.Ten)], d, x.DiaChi);
        }
        void Them(IEnumerable<string> tens, DiemDen d, string? diaChi = null)
        {
            // Có đủ tên thì một nút; mô hình nhắc riêng từng phần thì mỗi phần một nút
            var dau = true;
            foreach (var ten in tens)
            {
                if (ViTri(text, ten) is >= 0 and var p) { thay.Add((p, ten.Length, ten, d, diaChi)); if (dau) return; }
                dau = false;
            }
        }
        // "Chợ Đà Lạt" nằm trong "Chợ Đà Lạt và chợ đêm": giữ tên dài nhất tại mỗi chỗ
        var giu = new List<(int Pos, int Len, string Ten, DiemDen D, string? DiaChi)>();
        foreach (var x in thay.OrderByDescending(x => x.Len).ThenBy(x => x.Pos))
            if (giu.All(g => x.Pos >= g.Pos + g.Len || g.Pos >= x.Pos + x.Len)) giu.Add(x);
        return giu.OrderBy(x => x.Pos).Take(ToiDa)
            .Select(x => Nut(x.Ten, Ghep(x.DiaChi is { Length: < 60 } dc && dc.Any(char.IsDigit) ? [x.Ten, BoNgoac(dc)] : [MotNoi(x.Ten)], x.D, x.D.QuocGia))).ToList();
    }

    // Tên trong dữ liệu, rồi tới từng phần nếu mô hình chỉ nhắc một phần: "Nhà thờ Đức Bà và Bưu điện Thành phố"
    private static IEnumerable<string> TenTim(string ten)
    {
        var goc = BoNgoac(ten.Normalize(NormalizationForm.FormC));
        yield return goc;
        foreach (var p in goc.Split([" và ", ", "], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            if (p != goc && p.Split(' ').Length >= 3) yield return char.ToUpper(p[0]) + p[1..];
    }

    /// <summary>Google Maps tìm từng nơi một: tên gộp hai nơi thì tìm nơi đầu.</summary>
    private static string MotNoi(string ten) => ten.Split(" và ")[0] is var dau && dau.Split(' ').Length >= 2 ? dau : ten;

    public static int ViTri(string text, string ten)
    {
        for (var i = text.IndexOf(ten, StringComparison.OrdinalIgnoreCase); i >= 0; i = text.IndexOf(ten, i + 1, StringComparison.OrdinalIgnoreCase))
            if ((i == 0 || !char.IsLetterOrDigit(text[i - 1])) && (i + ten.Length == text.Length || !char.IsLetterOrDigit(text[i + ten.Length]))) return i;
        return -1;
    }
}
