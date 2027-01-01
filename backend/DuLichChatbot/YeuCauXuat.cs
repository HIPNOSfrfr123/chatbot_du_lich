using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>Nút tải file dưới một câu trả lời. Loai: lich-trinh, tra-loi, tat-ca. Dang: các dạng file, dạng khách muốn đứng đầu.
/// Lui: câu trả lời cần xuất cách câu trả lời gần nhất bao nhiêu (0 là gần nhất, không đếm các lượt chỉ yêu cầu xuất file).
/// TuTai: khách đã nói rõ dạng file nên tải luôn. Lenh: lượt này chỉ yêu cầu xuất file, không có nội dung để xuất.</summary>
public sealed record NutXuat(string Loai, IReadOnlyList<string> Dang, int Lui, bool TuTai, bool Lenh);

/// <summary>
/// Hiểu câu "xuất lịch trình ra PDF", "in cả cuộc trò chuyện ra file word". Câu chỉ yêu cầu xuất file thì trả lời ngay,
/// không gọi mô hình (không tốn lượt). Câu vừa hỏi vừa xin file ("lịch trình 3 ngày Đà Lạt, xuất ra pdf") thì vẫn hỏi mô hình rồi kèm nút tải.
/// </summary>
public static partial class YeuCauXuat
{
    public sealed record YeuCau(string Loai, IReadOnlyList<string> Dang, bool RoDang, bool XinExcel);

    private const string CoMayTai = "Nếu máy chưa tự tải, bạn bấm nút bên dưới.", ChonDang = "Bạn chọn dạng file ở nút bên dưới nhé.";
    private const string ChuaCoLich = "Cuộc trò chuyện này chưa có lịch trình nào để xuất. Bạn cho mình biết muốn đi đâu, mấy ngày, mình lên lịch rồi xuất file cho bạn.";
    private const string ChuaCoGi = "Chưa có nội dung nào để xuất. Bạn hỏi mình về chuyến đi trước, rồi nhắn \"xuất ra PDF\" hoặc \"xuất ra Word\" nhé.";

    [GeneratedRegex(@" (pdf|docx?|docs|word|txt|excel|xlsx) ")]
    private static partial Regex DangManh();
    [GeneratedRegex(@" (file|tệp|tep|văn bản|van ban) ")]
    private static partial Regex TuFile();
    [GeneratedRegex(@" (xuất|xuat|in|tải|tai|lưu|luu|tạo|tao|chuyển|chuyen|export|download|gửi|gui|đưa|dua|ghi|cho|lấy|lay) ")]
    private static partial Regex DongTu();
    [GeneratedRegex(@" (?:(?:xuất|xuat|in|export) (?:\S+ ){0,4}?(?:lịch trình|lich trinh|lịch|lich|trò chuyện|tro chuyen|đoạn chat|doan chat|lịch sử chat|lich su chat|hội thoại|hoi thoai|câu trả lời|cau tra loi|nội dung|noi dung|ra giấy|ra giay)|(?:tải|tai|lưu|luu|download) (?:\S+ ){0,3}?(?:lịch trình|lich trinh|cuộc trò chuyện|cuoc tro chuyen|đoạn chat|doan chat|lịch sử chat|lich su chat)) ")]
    private static partial Regex XuatKhongNoiDang();
    [GeneratedRegex(@" (?:lich su (?:chat|tro chuyen|hoi thoai|nhan tin)|(?:cuoc|doan|toan bo|tat ca|ca|het) (?:cuoc |doan |lich su |noi dung )*(?:tro chuyen|chat|noi chuyen|hoi thoai|tin nhan)|tu (?:luc )?(?:dau|bat dau)(?! tien)|toan bo (?:noi dung|nhung gi)|tat ca (?:noi dung|nhung gi)) ")]
    private static partial Regex CaCuoc();
    [GeneratedRegex(@" (?:lich trinh|lich|ke hoach|hanh trinh|tour) ")]
    private static partial Regex LichTrinh();
    // Phần "rồi xuất ra file pdf và word giúp mình" trong câu: bỏ đi trước khi hỏi mô hình
    [GeneratedRegex(@"[\s,;.]*(?:\b(?:rồi|roi|và|va|sau đó|sau do|xong|đồng thời)\b[\s,]*)*(?:\b(?:xuất|xuat|in|tải|tai|lưu|luu|chuyển|chuyen|gửi|gui|tạo|tao|làm|lam|đưa|dua|ghi|export|download)\b[\s]*)?(?:\b(?:lại|lai|nó|no|giúp|giup|cho|tôi|toi|mình|minh|em|ra|thành|thanh|dưới|duoi|dạng|dang|luôn|luon|về|ve|máy|may|một|mot|bằng|bang)\b\s*)*(?:\b(?:file|tệp|tep|bản|ban)\b\s*)?\b(?:google\s+)?(?:pdf|docx?|docs|word|txt|excel|xlsx)\b(?:[\s,/]*(?:\b(?:và|va|hoặc|hoac|hay)\b\s*)?(?:\b(?:file|tệp|tep|bản|ban)\b\s*)?\b(?:pdf|docx?|docs|word|txt|excel|xlsx)\b)*(?:\s*\b(?:giúp|giup|cho|tôi|toi|mình|minh|em|với|voi|nhé|nhe|luôn|luon|nha|đi|ạ|a)\b)*", RegexOptions.IgnoreCase)]
    private static partial Regex DoanXinFile();

    /// <summary>Null nếu câu không xin file.</summary>
    public static YeuCau? Doc(string cau)
    {
        var mat = QuestionParser.Surface(cau);
        var bo = TextUtil.Normalize(cau);
        var dang = new List<string>();
        foreach (Match m in DangManh().Matches(mat.Replace(" ", "  ")))
            if ((m.Groups[1].Value switch { "pdf" => "pdf", "txt" => "txt", "excel" or "xlsx" => null, _ => "docx" }) is { } d && !dang.Contains(d)) dang.Add(d);
        var coDang = DangManh().IsMatch(mat);
        if (!coDang && !(TuFile().IsMatch(mat) && DongTu().IsMatch(mat)) && !XuatKhongNoiDang().IsMatch(mat)) return null;
        if (!coDang && Regex.IsMatch(mat, " (?:văn bản|van ban) ")) dang.Add("txt");
        var ro = dang.Count > 0;
        foreach (var d in new[] { "pdf", "docx", "txt" }) if (!dang.Contains(d)) dang.Add(d);
        var tatCa = CaCuoc().IsMatch(bo) && !Regex.IsMatch(bo, @" (?:toan bo|tat ca|ca) (?:cai )?lich trinh ");
        return new(tatCa ? "tat-ca" : LichTrinh().IsMatch(bo) ? "lich-trinh" : "tra-loi", dang, ro, Regex.IsMatch(mat, @" (?:excel|xlsx) "));
    }

    /// <summary>Câu hỏi đã bỏ phần xin file, để tra dữ liệu và hỏi mô hình.</summary>
    public static string BoPhanXinFile(string cau)
    {
        var t = DoanXinFile().Replace(cau.Normalize(), " ").Trim(' ', ',', ';', '.');
        return t.Length >= 5 ? t : cau;
    }

    public static bool LaTraLoi(string traLoi) => traLoi is ChuaCoLich or ChuaCoGi || traLoi.EndsWith(CoMayTai, StringComparison.Ordinal) || traLoi.EndsWith(ChonDang, StringComparison.Ordinal);

    /// <summary>
    /// Câu chỉ yêu cầu xuất file: trả về câu trả lời và nút tải. Trả về null nếu khách còn hỏi nội dung mới, khi đó phải hỏi mô hình.
    /// truoc: các lượt hỏi đáp trước đó (cũ trước), đã bỏ những lượt chỉ yêu cầu xuất file.
    /// </summary>
    public static (string TraLoi, NutXuat? Nut)? XuLy(string cau, YeuCau yc, IReadOnlyList<(string Hoi, string Dap)> truoc, TravelSnapshot s, DateTime now)
    {
        var con = BoPhanXinFile(cau);
        var hoi = con == cau && yc.RoDang && DoanXinFile().Match(cau.Normalize()).Length >= cau.Trim().Length - 1
            ? null : TravelRetriever.Detect(s, con, [], now);
        var noi = hoi?.Destinations ?? [];
        var loai = yc.Loai;
        var lui = 0;
        if (loai != "tat-ca" && hoi is not null && (noi.Count > 0 || hoi.CountriesFound.Count > 0 || hoi.Region is not null || hoi.Near is not null || hoi.Months.Count > 0 || hoi.DaysAsked is not null))
        {
            // "Xuất lịch trình Đà Lạt ra pdf": nếu đã có lịch trình đó thì xuất chính nó, chưa có thì hỏi mô hình
            lui = loai != "lich-trinh" ? -1 : Tim(x => (noi.Count > 0 || hoi.DaysAsked is not null)
                && noi.All(d => TextUtil.Normalize(x.Hoi + " " + x.Dap).Contains(" " + TextUtil.Normalize(d.Ten.Split(" (")[0]).Trim() + " ", StringComparison.Ordinal))
                && (hoi.DaysAsked is not { } n || n == XuatNoiDung.SoNgay(x.Dap)));
            if (lui < 0) return null;
        }
        else if (truoc.Count == 0) return (loai == "lich-trinh" ? ChuaCoLich : ChuaCoGi, null);
        else if (loai == "lich-trinh" && (lui = Tim(_ => true)) < 0) return (ChuaCoLich, null);
        else if (loai == "tra-loi" && XuatNoiDung.SoNgay(truoc[^1].Dap) > 0) loai = "lich-trinh";

        var chon = truoc[truoc.Count - 1 - lui];
        var ten = loai switch { "tat-ca" => "cả cuộc trò chuyện", "lich-trinh" => $"**{XuatNoiDung.TenLichTrinh(chon.Hoi, chon.Dap, s)}**", _ => "câu trả lời vừa rồi" };
        var tenDang = yc.Dang[0] switch { "pdf" => "PDF", "docx" => "Word", _ => "văn bản" };
        var dau = yc.XinExcel && !yc.RoDang ? "Mình chưa xuất được Excel. " : "";
        return (yc.RoDang ? $"Mình xuất {ten} ra {tenDang} cho bạn đây. {CoMayTai}" : $"{dau}Mình xuất {ten} thành file cho bạn được. {ChonDang}",
            new NutXuat(loai, yc.Dang, lui, yc.RoDang, true));

        int Tim(Func<(string Hoi, string Dap), bool> dung)
        {
            for (var i = truoc.Count - 1; i >= 0; i--)
                if (XuatNoiDung.SoNgay(truoc[i].Dap) > 0 && dung(truoc[i])) return truoc.Count - 1 - i;
            return -1;
        }
    }

    /// <summary>Nút kèm câu trả lời của mô hình khi khách vừa hỏi vừa xin file.</summary>
    public static NutXuat KemTraLoi(YeuCau yc, string traLoi) =>
        new(yc.Loai == "tat-ca" ? "tat-ca" : XuatNoiDung.SoNgay(traLoi) > 0 ? "lich-trinh" : "tra-loi", yc.Dang, 0, yc.RoDang, false);

    /// <summary>Tính lại nút tải cho cuộc trò chuyện cũ khi khách mở lại.</summary>
    public static List<HistoryMessage> GanNut(IReadOnlyList<HistoryMessage> tin, TravelSnapshot s, DateTime now)
    {
        var ra = new List<HistoryMessage>(tin.Count);
        var truoc = new List<(string, string)>();
        for (var i = 0; i < tin.Count; i++)
        {
            var hoi = i > 0 && tin[i - 1].Role == "user" ? tin[i - 1].Content : "";
            if (tin[i].Role == "user") { ra.Add(tin[i]); continue; }
            var yc = Doc(hoi);
            NutXuat? nut = null;
            if (LaTraLoi(tin[i].Content)) nut = (yc is null ? null : XuLy(hoi, yc, truoc, s, now)?.Nut) ?? new("", [], 0, false, true);
            else
            {
                truoc.Add((hoi, tin[i].Content));
                if (yc is not null) nut = KemTraLoi(yc, tin[i].Content);
            }
            ra.Add(tin[i] with { Xuat = nut is null ? null : nut with { TuTai = false } });
        }
        return ra;
    }
}
