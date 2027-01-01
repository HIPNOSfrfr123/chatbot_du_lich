using System.Text;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace DuLichChatbot;

/// <summary>Ghi nội dung ra PDF khổ A4. Phông Be Vietnam Pro nhúng sẵn trong chương trình nên máy nào cũng hiện đúng dấu tiếng Việt.</summary>
public static class XuatPdf
{
    private const string Phong = "BeVietnamPro";

    private sealed class PhongChu : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string ten, bool dam, bool nghieng) =>
            dam ? new("SemiBold", false, nghieng) : new(nghieng ? "Italic" : "Regular");
        public byte[]? GetFont(string kieu)
        {
            using var s = typeof(XuatPdf).Assembly.GetManifestResourceStream($"phong-chu.BeVietnamPro-{kieu}.ttf")!;
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }
    }

    private static readonly HashSet<int> CoTrongPhong;
    static XuatPdf()
    {
        var phong = new PhongChu();
        GlobalFontSettings.FontResolver = phong;
        CoTrongPhong = DocBangChu(phong.GetFont("Regular")!);
    }

    /// <summary>Các ký tự phông có (bảng cmap dạng 4), để không in ra ô vuông thay cho chữ Hoa, Thái, biểu tượng cảm xúc...</summary>
    private static HashSet<int> DocBangChu(byte[] f)
    {
        int U16(int i) => f[i] << 8 | f[i + 1];
        int U32(int i) => U16(i) << 16 | U16(i + 2);
        var co = new HashSet<int>();
        for (var t = 0; t < U16(4); t++)
        {
            var o = 12 + 16 * t;
            if (Encoding.ASCII.GetString(f, o, 4) != "cmap") continue;
            var cmap = U32(o + 8);
            for (var i = 0; i < U16(cmap + 2); i++)
            {
                var b = cmap + U32(cmap + 4 + 8 * i + 4);
                if (U16(b) != 4) continue;
                var doan = U16(b + 6) / 2;
                for (var d = 0; d < doan; d++)
                    for (int c = U16(b + 16 + 2 * doan + 2 * d), het = U16(b + 14 + 2 * d); c <= het && c != 0xFFFF; c++)
                    {
                        var lech = b + 16 + 6 * doan + 2 * d;
                        var glyph = U16(lech) == 0 ? c + U16(b + 16 + 4 * doan + 2 * d) & 0xFFFF : U16(lech + U16(lech) + 2 * (c - U16(b + 16 + 2 * doan + 2 * d)));
                        if (glyph != 0) co.Add(c);
                    }
            }
        }
        return co;
    }

    private static readonly Dictionary<char, string> TienTe = new()
    { ['₹'] = "INR ", ['₩'] = "KRW ", ['฿'] = "THB ", ['₱'] = "PHP ", ['₭'] = "LAK ", ['៛'] = "KHR ", ['₮'] = "MNT ", ['₺'] = "TRY ", ['₽'] = "RUB ", ['→'] = "-", ['−'] = "-", ['‑'] = "-", ['\u202f'] = " ", ['ː'] = ":", ['″'] = "\"", ['′'] = "'" };

    /// <summary>Bỏ chữ phông không có; daBo báo có bỏ chữ cái (chữ Hoa, Thái...), không tính biểu tượng cảm xúc.</summary>
    public static string ThayChu(string s, ref bool daBo)
    {
        s = s.Normalize(NormalizationForm.FormC);
        if (s.All(c => c < 127 || CoTrongPhong.Contains(c))) return s;
        var sb = new StringBuilder();
        foreach (var r in s.EnumerateRunes())
        {
            if (r.Value is '\n' or '\t' || CoTrongPhong.Contains(r.Value)) sb.Append(r);
            else if (r.IsBmp && TienTe.TryGetValue((char)r.Value, out var thay)) sb.Append(thay);
            else if (Rune.IsLetter(r)) daBo = true;
        }
        var t = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"[ ]*\(\s*[,;/·\-]*\s*\)", "");
        return System.Text.RegularExpressions.Regex.Replace(t, " {2,}", " ");
    }

    private static readonly Color Chinh = new(0x0C, 0x75, 0x68), Chu = new(0x12, 0x26, 0x2F), Mo = new(0x5D, 0x6F, 0x76),
        Vang = new(0x96, 0x59, 0x0A), Ke = new(0xD5, 0xE0, 0xDD), Nen = new(0xEE, 0xF6, 0xF4);

    public static byte[] Tao(BanXuat b, byte[]? logo)
    {
        var daBo = false;
        string T(string s) => ThayChu(s, ref daBo);
        void Viet(Paragraph p, string s, IReadOnlyList<SourceLink>? quan = null)
        {
            foreach (var (chu, dam, nghieng) in XuatNoiDung.Kieu(s))
            {
                if (dam && quan?.FirstOrDefault(q => q.Label == chu.Trim()) is { } lien && T(chu).Trim() is { Length: > 0 } ten)
                {
                    var link = p.AddHyperlink(new Uri(lien.Url).AbsoluteUri, HyperlinkType.Web);
                    link.Font.Color = Chinh;
                    link.AddFormattedText(ten, TextFormat.Bold);
                    continue;
                }
                var kieu = dam ? TextFormat.Bold : nghieng ? TextFormat.Italic : TextFormat.NotBold;
                var dong = T(chu).Split('\n');
                for (var i = 0; i < dong.Length; i++)
                {
                    if (i > 0) p.AddLineBreak();
                    if (dong[i].Length > 0) p.AddFormattedText(dong[i], kieu);
                }
            }
        }

        var doc = new Document();
        doc.Info.Title = b.TieuDe;
        doc.Info.Author = "Travelowkey";
        var goc = doc.Styles[StyleNames.Normal]!;
        goc.Font.Name = Phong; goc.Font.Size = 10; goc.Font.Color = Chu;
        goc.ParagraphFormat.SpaceAfter = 6;
        goc.ParagraphFormat.LineSpacingRule = LineSpacingRule.Multiple;
        goc.ParagraphFormat.LineSpacing = 1.15;
        Style S(string ten, double co, Color mau, double truoc = 0, double sau = 6, bool dam = false)
        {
            var s = doc.Styles.AddStyle(ten, StyleNames.Normal);
            s.Font.Size = co; s.Font.Color = mau; s.Font.Bold = dam;
            s.ParagraphFormat.SpaceBefore = truoc; s.ParagraphFormat.SpaceAfter = sau;
            return s;
        }
        S("TenBai", 19, Chinh, 10, 2, true);
        S("PhuDe", 9, Mo, 0, 14);
        var ngayS = S("Ngay", 11.5, Chinh, 12, 4, true);
        ngayS.ParagraphFormat.KeepWithNext = true;
        ngayS.ParagraphFormat.Shading.Color = Nen;
        ngayS.ParagraphFormat.Borders.Distance = 5;
        ngayS.ParagraphFormat.Borders.Color = Nen;
        ngayS.ParagraphFormat.LeftIndent = 5; ngayS.ParagraphFormat.RightIndent = 5;
        S("Muc2", 11, Chu, 10, 4, true).ParagraphFormat.KeepWithNext = true;
        S("Buoi", 10, Vang, 0, 0, true);
        S("O", 10, Chu, 0, 2);
        S("ChiTiet", 9, Mo, 0, 2).ParagraphFormat.LeftIndent = 10;
        S("GhiChu", 8.5, Mo, 8, 4).Font.Italic = true;
        var hoiS = S("CauHoi", 10, Chu, 16, 8);
        hoiS.ParagraphFormat.KeepWithNext = true;
        hoiS.ParagraphFormat.LeftIndent = 8;
        hoiS.ParagraphFormat.Shading.Color = Nen;
        hoiS.ParagraphFormat.Borders.Left.Color = Chinh;
        hoiS.ParagraphFormat.Borders.Left.Width = 2.5;
        hoiS.ParagraphFormat.Borders.DistanceFromLeft = 6;
        hoiS.ParagraphFormat.Borders.DistanceFromTop = hoiS.ParagraphFormat.Borders.DistanceFromBottom = 4;
        S("Nguon", 7.5, Mo, 0, 2);

        var sec = doc.AddSection();
        sec.PageSetup = doc.DefaultPageSetup.Clone();
        sec.PageSetup.PageFormat = PageFormat.A4;
        sec.PageSetup.LeftMargin = sec.PageSetup.RightMargin = Unit.FromCentimeter(2);
        sec.PageSetup.TopMargin = Unit.FromCentimeter(1.8);
        sec.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        sec.PageSetup.FooterDistance = Unit.FromCentimeter(1);
        var chan = sec.Footers.Primary.AddParagraph();
        chan.Style = "Nguon";
        chan.Format.AddTabStop(Unit.FromCentimeter(17), TabAlignment.Right);
        chan.AddText("Travelowkey · " + XuatNoiDung.TrangWeb["https://".Length..]);
        chan.AddTab();
        chan.AddText("Trang ");
        chan.AddPageField();
        chan.AddText("/");
        chan.AddNumPagesField();

        if (logo is not null)
        {
            var hinh = sec.AddImage("base64:" + Convert.ToBase64String(logo));
            hinh.Height = Unit.FromCentimeter(1.3);
            hinh.LockAspectRatio = true;
        }
        sec.AddParagraph(T(b.TieuDe), "TenBai");
        sec.AddParagraph(b.PhuDe, "PhuDe");

        foreach (var l in b.Luot)
        {
            if (b.HienCauHoi && l.Hoi is not null)
            {
                var p = sec.AddParagraph("", "CauHoi");
                p.AddFormattedText("Bạn: ", TextFormat.Bold);
                Viet(p, l.Hoi.Replace("*", ""));
            }
            Table? bang = null;
            Cell? o = null;
            var nguonDau = true;
            foreach (var k in l.TraLoi)
            {
                if (k.Loai is LoaiKhoi.Buoi or LoaiKhoi.ChiTiet)
                {
                    if (bang is null)
                    {
                        bang = sec.AddTable();
                        bang.AddColumn(Unit.FromCentimeter(2));
                        bang.AddColumn(Unit.FromCentimeter(15));
                        bang.TopPadding = 3; bang.BottomPadding = 2;
                        bang.Rows.LeftIndent = 0;
                        o = null;
                    }
                    if (o is null || k.Loai == LoaiKhoi.Buoi && k.Nhan != "")
                    {
                        var hang = bang.AddRow();
                        hang.Borders.Bottom.Color = Ke; hang.Borders.Bottom.Width = 0.5;
                        if (k.Nhan is { Length: > 0 }) { hang.Cells[0].AddParagraph(k.Nhan).Style = "Buoi"; o = hang.Cells[1]; }
                        else { hang.Cells[0].MergeRight = 1; o = hang.Cells[0]; }
                    }
                    var q = o.AddParagraph();
                    q.Style = k.Loai == LoaiKhoi.ChiTiet ? "ChiTiet" : "O";
                    Viet(q, k.Chu, k.Quan);
                    continue;
                }
                if (bang is not null) { sec.AddParagraph().Format.SpaceAfter = 0; sec.LastParagraph!.Format.LineSpacingRule = LineSpacingRule.Exactly; sec.LastParagraph.Format.LineSpacing = 5; }
                bang = null;
                var p = sec.AddParagraph();
                switch (k.Loai)
                {
                    case LoaiKhoi.Ngay:
                        p.Style = "Ngay";
                        p.AddText(k.Chu);
                        if (k.Nhan is not null)
                        {
                            p.AddSpace(3);
                            var phu = p.AddFormattedText(T(k.Nhan), TextFormat.NotBold);
                            phu.Size = 9.5; phu.Color = Mo;
                        }
                        break;
                    case LoaiKhoi.TieuDe: p.Style = "Muc2"; p.AddText(T(k.Chu.Replace("*", ""))); break;
                    case LoaiKhoi.Muc:
                        p.Format.LeftIndent = 14 + 14 * k.Cap; p.Format.FirstLineIndent = -12; p.Format.SpaceAfter = 3.5;
                        p.Format.AddTabStop(14 + 14 * k.Cap);
                        var dau = p.AddFormattedText(k.Nhan is null ? k.Cap == 0 ? "•" : "–" : k.Nhan + ".");
                        dau.Color = Chinh;
                        p.AddTab();
                        Viet(p, k.Chu, k.Quan);
                        break;
                    case LoaiKhoi.GhiChu: p.Style = "GhiChu"; Viet(p, k.Chu); break;
                    case LoaiKhoi.Nguon:
                        p.Style = "Nguon";
                        if (nguonDau) p.Format.SpaceBefore = 8;
                        nguonDau = false;
                        Viet(p, k.Chu);
                        break;
                    default: Viet(p, k.Chu, k.Quan); break;
                }
            }
            foreach (var n in l.Nguon)
            {
                var p = sec.AddParagraph("", "Nguon");
                var link = p.AddHyperlink(new Uri(n.Url).AbsoluteUri, HyperlinkType.Web);
                link.Font.Color = Chinh;
                link.AddText(T(n.Label));
                p.AddText(" (" + n.License + ")");
            }
        }
        sec.AddParagraph(XuatNoiDung.LuuYCuoi, "GhiChu");
        if (daBo) sec.AddParagraph("Một vài tên viết bằng chữ nước ngoài (Hoa, Nhật, Thái...) không hiện được trong PDF. Bản Word có đủ.", "GhiChu");

        var r = new PdfDocumentRenderer { Document = doc };
        r.RenderDocument();
        using var ms = new MemoryStream();
        r.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }
}
