using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

public enum LoaiKhoi { Doan, TieuDe, Ngay, Buoi, ChiTiet, Muc, GhiChu, Nguon }
/// <summary>Một khối nội dung. Nhan: "Sáng" của buổi, số thứ tự của mục, phần sau "Ngày 1"; Cap: cấp thụt của danh sách.</summary>
public sealed record Khoi(LoaiKhoi Loai, string Chu, string? Nhan = null, int Cap = 0)
{
    /// <summary>Quán ăn được nhắc trong khối này, kèm đường dẫn Google Maps để gắn vào tên (chữ in đậm).</summary>
    public IReadOnlyList<SourceLink> Quan { get; init; } = [];
}
/// <summary>Một câu hỏi và câu trả lời.</summary>
public sealed record LuotXuat(string? Hoi, IReadOnlyList<Khoi> TraLoi, IReadOnlyList<SourceLink> Nguon);
public sealed record BanXuat(string TieuDe, string PhuDe, bool HienCauHoi, IReadOnlyList<LuotXuat> Luot);
/// <summary>Giao diện gửi lên. Loai: lich-trinh, tra-loi (một câu trả lời) hoặc tat-ca; Dang: pdf, docx, txt.</summary>
public sealed record XuatRequest(string? Dang, string? Loai, string? TieuDe, List<HistoryMessage>? Messages);

/// <summary>
/// Xuất lịch trình, câu trả lời hoặc cả cuộc trò chuyện ra file. Nội dung do trình duyệt gửi lên (chính là phần khách đang xem),
/// nên vẫn xuất được khi máy chủ miễn phí khởi động lại và mất lịch sử. Máy chủ không lưu file.
/// </summary>
public static partial class XuatNoiDung
{
    public const int SoTinToiDa = 400, SoChuToiDa = 400_000;
    public const int SoByteToiDa = 2 * 1024 * 1024;
    public const string LuuYCuoi = "Nội dung do AI soạn từ dữ liệu có sẵn. Hãy kiểm tra lại giá, giờ mở cửa trước khi đi.";

    // ---------- Đọc câu trả lời (markdown đơn giản), cùng quy tắc với renderAnswer trong app.js ----------
    [GeneratedRegex(@"^(Thông tin nhà hàng|Nguồn: Wikivoyage|Nguồn: dữ liệu nhóm tự biên soạn|Nguồn: địa chỉ, bản đồ|Nguồn: danh bạ|Địa điểm tham quan của .+ (phỏng dịch|lấy) từ Wikivoyage|Thông tin về .+ từ Wikivoyage)")]
    private static partial Regex DongNguon();
    [GeneratedRegex(@"^(Ngày cập nhật trên Wikivoyage|Wikivoyage không ghi ngày cập nhật cho)")]
    private static partial Regex DongNgayCapNhat();
    [GeneratedRegex(@"^(Ngày\s+\d+)\s*(?:[:.\-–—]\s*)?(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex DongNgay();
    [GeneratedRegex(@"^((?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày))\s*[:\-–]\s*(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex DongBuoi();
    [GeneratedRegex(@"^\s*(?:\*\*\s*(?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày)\s*(?:[:\-–]\s*\*\*|\*\*\s*[:\-–])|(\*\*)?\s*(?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày)\s*[:\-–])\s*", RegexOptions.IgnoreCase)]
    private static partial Regex DauBuoi();
    [GeneratedRegex(@"^(\s*)(?:[-*•+]|(\d+)[.)])\s+(.*)$")]
    private static partial Regex GachDau();
    [GeneratedRegex(@"^\s*(#{1,4})\s+(.*)$")]
    private static partial Regex DongTieuDe();
    [GeneratedRegex(@", mã (diem_den:\d+ .*)\.$", RegexOptions.Multiline)]
    private static partial Regex MaDuLieu();
    [GeneratedRegex(@"diem_den:\d+ \((.*?)\)(?=, diem_den|$)")]
    private static partial Regex TenTrongMa();
    [GeneratedRegex(@"\*\*([^*]+)\*\*|\*([^*\s][^*]*?)\*")]
    private static partial Regex ChuDam();

    private static string Tron(string s) => s.Replace("**", "").Replace("__", "").Trim();
    private static string HoaDau(string s) => s.Length == 0 ? s : char.ToUpper(s[0], CultureInfo.InvariantCulture) + s[1..];

    public static List<Khoi> Doc(string traLoi)
    {
        var chu = MaDuLieu().Replace(traLoi.Replace("\r", ""), m => " (" + string.Join(", ", TenTrongMa().Matches(m.Groups[1].Value).Select(x => x.Groups[1].Value)) + ").");
        var dong = chu.Split('\n').ToList();
        var cuoi = new List<Khoi>();
        while (dong.Count > 0)
        {
            var l = dong[^1].Trim();
            if (DongNgayCapNhat().IsMatch(l) || DongNguon().IsMatch(l)) cuoi.Insert(0, new(LoaiKhoi.Nguon, l));
            else if (l.Length > 0) break;
            dong.RemoveAt(dong.Count - 1);
        }

        var ra = new List<Khoi>();
        var thutDanhSach = new List<int>();
        bool trongNgay = false, coKhoang = false, noiDoan = false;
        int? thutGoc = null;
        string? buoi = null;
        void MoNgay(Match m)
        {
            var phu = Regex.Replace(m.Groups[2].Value.Trim().TrimEnd(':', '：').Trim(), @"^\((.*)\)$", "$1");
            ra.Add(new(LoaiKhoi.Ngay, m.Groups[1].Value, phu.Length > 0 ? phu : null));
            (trongNgay, coKhoang, noiDoan, thutGoc, buoi) = (true, false, false, null, null);
            thutDanhSach.Clear();
        }
        void ThemBuoi(int thut, string noiDung)
        {
            thutGoc ??= thut;
            if (thut > thutGoc && ra[^1].Loai is LoaiKhoi.Buoi or LoaiKhoi.ChiTiet) { ra.Add(new(LoaiKhoi.ChiTiet, noiDung)); return; }
            var m = DongBuoi().Match(Tron(noiDung));
            var ten = m.Success ? HoaDau(Regex.Replace(m.Groups[1].Value, @"^Buổi\s+", "", RegexOptions.IgnoreCase).ToLowerInvariant()) : null;
            ra.Add(new(LoaiKhoi.Buoi, m.Success ? DauBuoi().Replace(noiDung, "$1") : noiDung, ten is not null && ten == buoi ? "" : ten));
            buoi = ten;
        }

        foreach (var goc in dong)
        {
            var l = goc.TrimEnd();
            if (l.Trim().Length == 0) { noiDoan = false; coKhoang = true; continue; }
            var gach = GachDau().Match(l);
            var thut = gach.Success ? gach.Groups[1].Value.Replace("\t", "    ").Length : 0;
            var noiDung = gach.Success ? gach.Groups[3].Value : l.Trim();
            if (DongTieuDe().Match(l) is { Success: true } td)
            {
                thutDanhSach.Clear(); noiDoan = false;
                if (DongNgay().Match(Tron(td.Groups[2].Value)) is { Success: true } n) { MoNgay(n); continue; }
                trongNgay = false;
                ra.Add(new(LoaiKhoi.TieuDe, td.Groups[2].Value));
                continue;
            }
            if ((!gach.Success || thut == 0) && DongNgay().Match(Tron(noiDung)) is { Success: true } ng) { MoNgay(ng); continue; }
            var laBuoi = DongBuoi().IsMatch(Tron(noiDung));
            if (trongNgay && gach.Success && coKhoang && ra[^1].Loai != LoaiKhoi.Ngay && !laBuoi) trongNgay = false;
            if (trongNgay && (gach.Success || laBuoi)) { coKhoang = false; ThemBuoi(thut, noiDung); continue; }
            trongNgay = false;
            if (gach.Success)
            {
                noiDoan = false;
                while (thutDanhSach.Count > 0 && thut < thutDanhSach[^1]) thutDanhSach.RemoveAt(thutDanhSach.Count - 1);
                if (thutDanhSach.Count == 0 || thut > thutDanhSach[^1]) thutDanhSach.Add(thut);
                ra.Add(new(LoaiKhoi.Muc, noiDung, gach.Groups[2].Success ? gach.Groups[2].Value : null, Math.Min(thutDanhSach.Count - 1, 2)));
                continue;
            }
            thutDanhSach.Clear();
            var t = l.Trim();
            if (Regex.IsMatch(t, @"^\*[^*].*\*$|^_.*_$")) { noiDoan = false; ra.Add(new(LoaiKhoi.GhiChu, t[1..^1])); }
            else if (noiDoan) ra[^1] = ra[^1] with { Chu = ra[^1].Chu + "\n" + t };
            else { ra.Add(new(LoaiKhoi.Doan, t)); noiDoan = true; }
        }
        ra.AddRange(cuoi);
        return ra;
    }

    /// <summary>Tách **đậm**, *nghiêng* thành từng đoạn chữ.</summary>
    public static IEnumerable<(string Chu, bool Dam, bool Nghieng)> Kieu(string s)
    {
        var i = 0;
        foreach (Match m in ChuDam().Matches(s))
        {
            if (m.Index > i) yield return (s[i..m.Index], false, false);
            yield return m.Groups[1].Success ? (m.Groups[1].Value, true, false) : (m.Groups[2].Value, false, true);
            i = m.Index + m.Length;
        }
        if (i < s.Length) yield return (s[i..], false, false);
    }

    /// <summary>Số ngày của lịch trình trong câu trả lời; 0 nếu không phải lịch trình.</summary>
    public static int SoNgay(string traLoi)
    {
        var k = Doc(traLoi);
        return k.Any(x => x.Loai == LoaiKhoi.Buoi) ? k.Where(x => x.Loai == LoaiKhoi.Ngay).Select(x => x.Chu.ToLowerInvariant()).Distinct().Count() : 0;
    }

    /// <summary>"Lịch trình Đà Lạt 3 ngày": nơi lấy từ câu hỏi, không có thì lấy nơi được nhắc trong câu trả lời.</summary>
    public static string TenLichTrinh(string hoi, string traLoi, TravelSnapshot s)
    {
        List<string> Noi(string t) => s.DiemDens.Select(d => d.Ten.Split(" (")[0]).Distinct()
            .Select(ten => (ten, vt: TextUtil.Normalize(t).IndexOf(" " + TextUtil.Normalize(ten).Trim() + " ", StringComparison.Ordinal)))
            .Where(x => x.vt >= 0).OrderBy(x => x.vt).Select(x => x.ten).ToList();
        var noi = Noi(hoi);
        if (noi.Count == 0) noi = Noi(Regex.Split(traLoi, @"(?im)^\W*Ngày\s+1")[0]);
        if (noi.Count == 0) noi = Noi(traLoi).Take(1).ToList();
        return "Lịch trình " + (noi.Count > 0 ? string.Join(", ", noi.Take(4)) + " " : "") + SoNgay(traLoi) + " ngày";
    }

    /// <summary>Dựng nội dung để xuất. Ném ChatInputException nếu yêu cầu không hợp lệ.</summary>
    public static BanXuat Tao(XuatRequest r, TravelSnapshot s, DateTime now)
    {
        var tin = r.Messages ?? [];
        if (tin.Count is 0 or > SoTinToiDa || tin.Any(m => m?.Content is null) || tin.Sum(m => m.Content.Length) > SoChuToiDa)
            throw new ChatInputException(tin.Count == 0 ? "Chưa có nội dung để xuất." : "Cuộc trò chuyện quá dài để xuất một lần.");
        var luot = new List<LuotXuat>();
        string? hoi = null;
        foreach (var m in tin)
        {
            if (m.Role == "user") { if (hoi is not null) luot.Add(new(hoi, [], [])); hoi = Sach(m.Content); continue; }
            luot.Add(new(hoi, GanQuan(Doc(Sach(m.Content)), m.Sources ?? []), (m.Sources ?? []).Where(x => LaLinkNguon(x?.Url)).ToList()));
            hoi = null;
        }
        if (hoi is not null) luot.Add(new(hoi, [], []));
        var traLoi = tin.LastOrDefault(m => m.Role != "user")?.Content ?? "";
        var cauHoi = tin.LastOrDefault(m => m.Role == "user")?.Content ?? "";
        var ngay = "Xuất ngày " + now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var ten = Sach(r.TieuDe ?? "").ReplaceLineEndings(" ").Trim();
        if (ten.Length > 150) ten = ten[..147] + "...";
        return r.Loai switch
        {
            "lich-trinh" when SoNgay(traLoi) > 0 => new(TenLichTrinh(cauHoi, traLoi, s), ngay, false, luot),
            "tat-ca" => new("Cuộc trò chuyện: " + (ten.Length > 0 ? ten : ChatHistory.MakeTitle(tin[0].Content)), ngay, true, luot),
            _ => new(cauHoi.Length > 0 ? HoaDau(ChatHistory.MakeTitle(Sach(cauHoi))) : "Travelowkey", ngay, false, luot)
        };
    }

    /// <summary>Tên quán in đậm có link Google Maps, như khi xem trên web.</summary>
    private static List<Khoi> GanQuan(List<Khoi> khoi, IReadOnlyList<SourceLink> nguon)
    {
        var con = nguon.Where(n => LaLinkBanDo(n?.Url) && LaLinkBanDo(n?.Ghim)).ToList();
        return khoi.Select(k =>
        {
            var quan = new List<SourceLink>();
            foreach (var ten in Kieu(k.Chu).Where(x => x.Dam).Select(x => x.Chu.Trim()))
                if (con.Find(n => n.Label == ten) is { } q) { quan.Add(q); con.Remove(q); }
            return quan.Count == 0 ? k : k with { Quan = quan };
        }).ToList();
    }

    // Ký tự điều khiển làm hỏng file Word
    private static string Sach(string s) => new(s.Where(c => c is '\n' or '\t' || !char.IsControl(c) && c is not ('\uFFFE' or '\uFFFF') && c != '\u200b').ToArray());
    private static bool LaLinkNguon(string? u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && x.Scheme == "https"
        && (x.Host == "wikivoyage.org" || x.Host.EndsWith(".wikivoyage.org", StringComparison.Ordinal));

    private static bool LaLinkBanDo(string? u) => u is { Length: < 1000 } && u.StartsWith("https://www.google.com/maps/search/?api=1&query=", StringComparison.Ordinal) && Uri.TryCreate(u, UriKind.Absolute, out _);

    /// <summary>"lich-trinh-da-lat-3-ngay.pdf"</summary>
    public static string TenFile(BanXuat b, string dang)
    {
        var t = TextUtil.Normalize(b.TieuDe).Trim().Replace(' ', '-');
        t = new string(t.Where(c => char.IsAsciiLetterOrDigit(c) || c == '-').ToArray());
        if (t.Length > 60) t = t[..60].TrimEnd('-');
        return (t.Length > 0 ? t : "travelowkey") + "." + dang;
    }

    public static (byte[] File, string Kieu) Xuat(BanXuat b, string dang, byte[]? logo = null) => dang switch
    {
        "pdf" => (XuatPdf.Tao(b, logo), "application/pdf"),
        "docx" => (Docx(b), "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
        "txt" => (Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Txt(b).ReplaceLineEndings("\r\n"))).ToArray(), "text/plain; charset=utf-8"),
        _ => throw new ChatInputException("Chỉ xuất được PDF, Word hoặc văn bản.")
    };

    // ---------- Văn bản thường ----------
    public static string Txt(BanXuat b)
    {
        var sb = new StringBuilder(b.TieuDe.ToUpper(CultureInfo.GetCultureInfo("vi-VN")) + "\n" + b.PhuDe + "\n");
        foreach (var l in b.Luot)
        {
            if (b.HienCauHoi && l.Hoi is not null) sb.Append("\n----------------------------------------\nBẠN: " + l.Hoi + "\n\nTRAVELOWKEY:\n");
            var truoc = (LoaiKhoi?)null;
            foreach (var k in l.TraLoi)
            {
                var chu = string.Concat(Kieu(k.Chu).Select(x => x.Chu)).Replace(TimQuan.BamTen + " ", "");   // file chữ không bấm được, đã có sẵn link ở từng quán
                if (k.Quan.Count > 0) chu += " (" + string.Join(", ", k.Quan.Select(q => q.Ghim)) + ")";
                if (k.Loai is LoaiKhoi.Ngay or LoaiKhoi.TieuDe or LoaiKhoi.Doan or LoaiKhoi.GhiChu || truoc != k.Loai && k.Loai is LoaiKhoi.Muc or LoaiKhoi.Nguon && truoc != LoaiKhoi.Nguon) sb.Append('\n');
                sb.Append(k.Loai switch
                {
                    LoaiKhoi.Ngay => chu.ToUpper(CultureInfo.GetCultureInfo("vi-VN")) + (k.Nhan is null ? "" : ": " + k.Nhan),
                    LoaiKhoi.Buoi => k.Nhan is { Length: > 0 } ? $"  {k.Nhan}: {chu}" : "    " + chu,
                    LoaiKhoi.ChiTiet => "      - " + chu,
                    LoaiKhoi.Muc => new string(' ', 2 * k.Cap) + (k.Nhan is null ? "- " : k.Nhan + ". ") + chu,
                    _ => chu
                }).Append('\n');
                truoc = k.Loai;
            }
            foreach (var n in l.Nguon) sb.Append($"{n.Label}: {n.Url} ({n.License})\n");
        }
        return sb.Append($"\n{LuuYCuoi}\nTravelowkey: {TrangWeb}\n").ToString();
    }

    public const string TrangWeb = "https://tro-ly-du-lich.onrender.com";

    // ---------- Word (.docx): file nén gồm vài file XML, tự viết nên không cần thêm thư viện ----------
    private const string NsW = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"";
    private static string X(string s) => SecurityElement.Escape(s);

    private static string Run(string chu, string them = "") =>
        string.Join("<w:r><w:br/></w:r>", chu.Split('\n').Select(d => $"<w:r>{(them.Length > 0 ? $"<w:rPr>{them}</w:rPr>" : "")}<w:t xml:space=\"preserve\">{X(d)}</w:t></w:r>"));
    private static string P(string kieu, string runs, string them = "") => $"<w:p><w:pPr><w:pStyle w:val=\"{kieu}\"/>{them}</w:pPr>{runs}</w:p>";

    private static byte[] Docx(BanXuat b)
    {
        var body = new StringBuilder(P("Title", Run(b.TieuDe)) + P("Subtitle", Run(b.PhuDe + " · Travelowkey")));
        var links = new List<string> { TrangWeb };
        string Link(string url, string chu, string them = "")
        {
            if (!links.Contains(url)) links.Add(url);
            return $"<w:hyperlink r:id=\"l{links.IndexOf(url)}\">{Run(chu, them + "<w:color w:val=\"0C7568\"/><w:u w:val=\"single\"/>")}</w:hyperlink>";
        }
        string Runs(Khoi k) => string.Concat(Kieu(k.Chu).Select(x => x.Dam && k.Quan.FirstOrDefault(q => q.Label == x.Chu.Trim()) is { } q ? Link(q.Url, x.Chu, "<w:b/>") : Run(x.Chu, (x.Dam ? "<w:b/>" : "") + (x.Nghieng ? "<w:i/>" : ""))));
        var soDanhSach = 1;   // 1: gạch đầu dòng; mỗi danh sách đánh số một mã riêng để đếm lại từ đầu
        foreach (var l in b.Luot)
        {
            if (b.HienCauHoi && l.Hoi is not null) body.Append(P("CauHoi", Run("Bạn: ", "<w:b/>") + Run(l.Hoi)));
            for (var i = 0; i < l.TraLoi.Count; i++)
            {
                var k = l.TraLoi[i];
                if (k.Loai is LoaiKhoi.Buoi or LoaiKhoi.ChiTiet)
                {
                    body.Append("<w:tbl><w:tblPr><w:tblW w:w=\"5000\" w:type=\"pct\"/><w:tblBorders><w:bottom w:val=\"single\" w:sz=\"4\" w:color=\"E0E8E6\"/><w:insideH w:val=\"single\" w:sz=\"4\" w:color=\"E0E8E6\"/></w:tblBorders><w:tblLayout w:type=\"fixed\"/><w:tblCellMar><w:top w:w=\"60\" w:type=\"dxa\"/><w:bottom w:w=\"60\" w:type=\"dxa\"/></w:tblCellMar></w:tblPr><w:tblGrid><w:gridCol w:w=\"1300\"/><w:gridCol w:w=\"8338\"/></w:tblGrid>");
                    while (i < l.TraLoi.Count && l.TraLoi[i].Loai is LoaiKhoi.Buoi or LoaiKhoi.ChiTiet)
                    {
                        var d = l.TraLoi[i++];
                        var o = new StringBuilder(d.Loai == LoaiKhoi.Buoi ? P("TrongBang", Runs(d)) : P("ChiTiet", Runs(d)));
                        while (i < l.TraLoi.Count && (l.TraLoi[i].Loai == LoaiKhoi.ChiTiet || l.TraLoi[i] is { Loai: LoaiKhoi.Buoi, Nhan: "" }))
                        {
                            o.Append(P(l.TraLoi[i].Loai == LoaiKhoi.ChiTiet ? "ChiTiet" : "TrongBang", Runs(l.TraLoi[i])));
                            i++;
                        }
                        body.Append("<w:tr><w:trPr><w:cantSplit/></w:trPr>" + (d.Nhan is { Length: > 0 }
                            ? $"<w:tc><w:tcPr><w:tcW w:w=\"1300\" w:type=\"dxa\"/></w:tcPr>{P("Buoi", Run(d.Nhan))}</w:tc><w:tc><w:tcPr><w:tcW w:w=\"8338\" w:type=\"dxa\"/></w:tcPr>{o}</w:tc>"
                            : $"<w:tc><w:tcPr><w:tcW w:w=\"9638\" w:type=\"dxa\"/><w:gridSpan w:val=\"2\"/></w:tcPr>{o}</w:tc>") + "</w:tr>");
                    }
                    i--;
                    body.Append("</w:tbl>" + P("Nho", ""));
                    continue;
                }
                var moiSo = k.Nhan == "1" || i == 0 || l.TraLoi[i - 1].Loai != LoaiKhoi.Muc;
                body.Append(k.Loai switch
                {
                    LoaiKhoi.Ngay => P("Heading1", Run(k.Chu) + (k.Nhan is null ? "" : Run("   " + k.Nhan, "<w:b w:val=\"0\"/><w:color w:val=\"5D6F76\"/><w:sz w:val=\"21\"/>"))),
                    LoaiKhoi.TieuDe => P("Heading2", Run(Tron(k.Chu))),
                    LoaiKhoi.Muc => P("ListParagraph", Runs(k), $"<w:numPr><w:ilvl w:val=\"{k.Cap}\"/><w:numId w:val=\"{(k.Nhan is null ? 1 : moiSo ? ++soDanhSach : soDanhSach)}\"/></w:numPr>"),
                    LoaiKhoi.GhiChu => P("GhiChu", Run(k.Chu)),
                    LoaiKhoi.Nguon => P("Nguon", Run(k.Chu)),
                    _ => P("Normal", Runs(k))
                });
            }
            foreach (var n in l.Nguon) body.Append(P("Nguon", Link(n.Url, n.Label) + Run(" (" + n.License + ")")));
        }
        body.Append(P("GhiChu", Run(LuuYCuoi + " ") + Link(TrangWeb, "Mở Travelowkey")));
        var trang = "<w:sectPr><w:footerReference w:type=\"default\" r:id=\"chan\"/><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\" w:header=\"567\" w:footer=\"567\" w:gutter=\"0\"/></w:sectPr>";

        static string S(string id, string ten, string ppr, string rpr, string cha = "Normal") =>
            $"<w:style w:type=\"paragraph\" w:styleId=\"{id}\"><w:name w:val=\"{ten}\"/>{(id == "Normal" ? "" : $"<w:basedOn w:val=\"{cha}\"/>")}<w:qFormat/><w:pPr>{ppr}</w:pPr><w:rPr>{rpr}</w:rPr></w:style>";
        var styles = $"<w:styles {NsW}><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Calibri\" w:eastAsia=\"Calibri\"/><w:color w:val=\"12262F\"/><w:sz w:val=\"22\"/><w:lang w:val=\"vi-VN\"/></w:rPr></w:rPrDefault></w:docDefaults>"
            + S("Normal", "Normal", "<w:spacing w:after=\"120\" w:line=\"276\" w:lineRule=\"auto\"/>", "").Replace("w:type=\"paragraph\"", "w:type=\"paragraph\" w:default=\"1\"")
            + S("Title", "Title", "<w:spacing w:after=\"40\"/>", "<w:b/><w:color w:val=\"0C7568\"/><w:sz w:val=\"40\"/>")
            + S("Subtitle", "Subtitle", "<w:pBdr><w:bottom w:val=\"single\" w:sz=\"8\" w:space=\"6\" w:color=\"0C7568\"/></w:pBdr><w:spacing w:after=\"240\"/>", "<w:color w:val=\"5D6F76\"/><w:sz w:val=\"20\"/>")
            + S("Heading1", "heading 1", "<w:keepNext/><w:spacing w:before=\"240\" w:after=\"80\"/><w:outlineLvl w:val=\"0\"/>", "<w:b/><w:color w:val=\"0C7568\"/><w:sz w:val=\"26\"/>")
            + S("Heading2", "heading 2", "<w:keepNext/><w:spacing w:before=\"180\" w:after=\"60\"/><w:outlineLvl w:val=\"1\"/>", "<w:b/><w:sz w:val=\"24\"/>")
            + S("ListParagraph", "List Paragraph", "<w:spacing w:after=\"60\"/>", "")
            + S("CauHoi", "Cau hoi", "<w:keepNext/><w:pBdr><w:left w:val=\"single\" w:sz=\"24\" w:space=\"8\" w:color=\"0C7568\"/></w:pBdr><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"EEF6F4\"/><w:spacing w:before=\"320\" w:after=\"160\"/><w:ind w:left=\"200\"/>", "")
            + S("TrongBang", "Trong bang", "<w:spacing w:after=\"20\"/>", "")
            + S("ChiTiet", "Chi tiet", "<w:spacing w:after=\"20\"/><w:ind w:left=\"240\"/>", "<w:color w:val=\"40545C\"/><w:sz w:val=\"20\"/>")
            + S("Buoi", "Buoi", "<w:spacing w:after=\"20\"/>", "<w:b/><w:color w:val=\"96590A\"/>")
            + S("GhiChu", "Ghi chu", "<w:spacing w:before=\"160\"/>", "<w:i/><w:color w:val=\"5D6F76\"/><w:sz w:val=\"19\"/>")
            + S("Nguon", "Nguon", "<w:spacing w:after=\"40\" w:line=\"240\" w:lineRule=\"auto\"/>", "<w:color w:val=\"5D6F76\"/><w:sz w:val=\"17\"/>")
            + S("Nho", "Khoang trong", "<w:spacing w:after=\"0\" w:line=\"120\" w:lineRule=\"exact\"/>", "<w:sz w:val=\"8\"/>") + "</w:styles>";
        string Cap(bool so) => string.Concat(Enumerable.Range(0, 3).Select(c => $"<w:lvl w:ilvl=\"{c}\"><w:start w:val=\"1\"/><w:numFmt w:val=\"{(so ? "decimal" : "bullet")}\"/><w:lvlText w:val=\"{(so ? $"%{c + 1}." : c == 0 ? "•" : "–")}\"/><w:lvlJc w:val=\"left\"/><w:pPr><w:ind w:left=\"{360 * (c + 1)}\" w:hanging=\"280\"/></w:pPr><w:rPr><w:color w:val=\"0C7568\"/></w:rPr></w:lvl>"));
        var numbering = $"<w:numbering {NsW}><w:abstractNum w:abstractNumId=\"0\"><w:multiLevelType w:val=\"hybridMultilevel\"/>{Cap(false)}</w:abstractNum><w:abstractNum w:abstractNumId=\"1\"><w:multiLevelType w:val=\"hybridMultilevel\"/>{Cap(true)}</w:abstractNum><w:num w:numId=\"1\"><w:abstractNumId w:val=\"0\"/></w:num>"
            + string.Concat(Enumerable.Range(2, soDanhSach - 1).Select(n => $"<w:num w:numId=\"{n}\"><w:abstractNumId w:val=\"1\"/><w:lvlOverride w:ilvl=\"0\"><w:startOverride w:val=\"1\"/></w:lvlOverride></w:num>")) + "</w:numbering>";
        const string soTrang = "<w:r><w:fldChar w:fldCharType=\"begin\"/></w:r><w:r><w:instrText xml:space=\"preserve\"> PAGE </w:instrText></w:r><w:r><w:fldChar w:fldCharType=\"separate\"/></w:r><w:r><w:t>1</w:t></w:r><w:r><w:fldChar w:fldCharType=\"end\"/></w:r>";
        const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";
        const string dau = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>", ct = "application/vnd.openxmlformats-officedocument.wordprocessingml.";

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void File(string ten, string xml)
            {
                using var w = new StreamWriter(zip.CreateEntry(ten, CompressionLevel.Fastest).Open(), new UTF8Encoding(false));
                w.Write(dau + xml);
            }
            File("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>"
                + $"<Override PartName=\"/word/document.xml\" ContentType=\"{ct}document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"{ct}styles+xml\"/><Override PartName=\"/word/numbering.xml\" ContentType=\"{ct}numbering+xml\"/><Override PartName=\"/word/footer1.xml\" ContentType=\"{ct}footer+xml\"/><Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/></Types>");
            File("_rels/.rels", $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"r1\" Type=\"{rel}officeDocument\" Target=\"word/document.xml\"/><Relationship Id=\"r2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/></Relationships>");
            File("docProps/core.xml", $"<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:title>{X(b.TieuDe)}</dc:title><dc:creator>Travelowkey</dc:creator></cp:coreProperties>");
            File("word/_rels/document.xml.rels", $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"s\" Type=\"{rel}styles\" Target=\"styles.xml\"/><Relationship Id=\"n\" Type=\"{rel}numbering\" Target=\"numbering.xml\"/><Relationship Id=\"chan\" Type=\"{rel}footer\" Target=\"footer1.xml\"/>"
                + string.Concat(links.Select((u, i) => $"<Relationship Id=\"l{i}\" Type=\"{rel}hyperlink\" Target=\"{X(new Uri(u).AbsoluteUri)}\" TargetMode=\"External\"/>")) + "</Relationships>");
            File("word/styles.xml", styles);
            File("word/numbering.xml", numbering);
            File("word/footer1.xml", $"<w:ftr {NsW}><w:p><w:pPr><w:pStyle w:val=\"Nguon\"/><w:jc w:val=\"right\"/></w:pPr>{Run("Travelowkey · Trang ")}{soTrang}</w:p></w:ftr>");
            File("word/document.xml", $"<w:document {NsW}><w:body>{body}{trang}</w:body></w:document>");
        }
        return ms.ToArray();
    }
}
