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

    private static string BoNgoac(string s) => Regex.Replace(s, @"\s*\([^()]*\)", "").Trim();

    private static SourceLink Nut(string ten, string noi) => new(ten, Tim(noi), GiayPhep, "") { BanDo = noi };

    /// <summary>Nơi trợ giúp: tên bản địa dễ tìm hơn ở nước ngoài; địa chỉ "gần đường..." chỉ là ước chừng nên không đưa vào ô tìm.</summary>
    public static SourceLink NutHoTro(HoTro h, TravelSnapshot s)
    {
        var ten = h.TenBanDia ?? BoNgoac(h.Ten);
        var noi = s.DiemDens.FirstOrDefault(d => d.Id == h.DiemDenId);
        var phan = new List<string> { ten };
        if (h.DiaChi is { } dc && !dc.StartsWith("gần ")) phan.Add(BoNgoac(dc));
        if (noi is not null) phan.Add(BoNgoac(noi.Ten));
        phan.Add(BoNgoac(h.QuocGia));
        return Nut(h.Ten, string.Join(", ", phan.Distinct()));
    }

    /// <summary>Địa điểm, quán, khách sạn của các điểm đến đã dùng, xếp theo thứ tự xuất hiện trong câu trả lời.</summary>
    public static List<SourceLink> Nuts(string reply, TravelSnapshot s, IReadOnlyCollection<int> usedIds)
    {
        var text = SourceAttribution.BoDongNguon(reply).Normalize(NormalizationForm.FormC);
        var thay = new List<(int Pos, int Len, string Ten, DiemDen D)>();
        foreach (var d in s.DiemDens.Where(d => usedIds.Contains(d.Id)))
        {
            foreach (var x in s.DiaDiems.Where(x => x.DiemDenId == d.Id)) Them(TenTim(x.Ten), d);
            foreach (var x in s.CoSos.Where(x => x.DiemDenId == d.Id && x.Ten.Length >= 6)) Them([BoNgoac(x.Ten)], d);
        }
        void Them(IEnumerable<string> tens, DiemDen d)
        {
            // Có đủ tên thì một nút; mô hình nhắc riêng từng phần thì mỗi phần một nút
            var dau = true;
            foreach (var ten in tens)
            {
                if (ViTri(text, ten) is >= 0 and var p) { thay.Add((p, ten.Length, ten, d)); if (dau) return; }
                dau = false;
            }
        }
        // "Chợ Đà Lạt" nằm trong "Chợ Đà Lạt và chợ đêm": giữ tên dài nhất tại mỗi chỗ
        var giu = new List<(int Pos, int Len, string Ten, DiemDen D)>();
        foreach (var x in thay.OrderByDescending(x => x.Len).ThenBy(x => x.Pos))
            if (giu.All(g => x.Pos >= g.Pos + g.Len || g.Pos >= x.Pos + x.Len)) giu.Add(x);
        return giu.OrderBy(x => x.Pos).Take(ToiDa)
            .Select(x => Nut(x.Ten, string.Join(", ", new[] { MotNoi(x.Ten), BoNgoac(x.D.Ten), BoNgoac(x.D.QuocGia) }.Distinct()))).ToList();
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

    private static int ViTri(string text, string ten)
    {
        for (var i = text.IndexOf(ten, StringComparison.OrdinalIgnoreCase); i >= 0; i = text.IndexOf(ten, i + 1, StringComparison.OrdinalIgnoreCase))
            if ((i == 0 || !char.IsLetterOrDigit(text[i - 1])) && (i + ten.Length == text.Length || !char.IsLetterOrDigit(text[i + ten.Length]))) return i;
        return -1;
    }
}
