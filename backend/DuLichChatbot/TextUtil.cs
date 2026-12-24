using System.Globalization;
using System.Text;

namespace DuLichChatbot;

public static class TextUtil
{
    // Viết tắt, cách gõ không dấu thường gặp (sau khi đã bỏ dấu)
    private static readonly Dictionary<string, string> Abbrev = new()
    {
        ["ko"] = "khong", ["k"] = "khong", ["kh"] = "khong", ["hok"] = "khong", ["bn"] = "bao nhieu", ["dc"] = "duoc",
        ["j"] = "gi", ["vs"] = "voi", ["sg"] = "sai gon", ["dl"] = "da lat", ["pq"] = "phu quoc", ["nt"] = "nha trang",
        ["dn"] = "da nang", ["ks"] = "khach san", ["ht"] = "homestay", ["lt"] = "lich trinh",
    };

    /// <summary>Chữ thường, bỏ dấu, đ thành d, chỉ giữ chữ và số, thay viết tắt; thêm khoảng trắng hai đầu để so khớp cụm từ.</summary>
    public static string Normalize(string s)
    {
        var d = s.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        var tokens = sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => Abbrev.TryGetValue(t, out var full) ? full : t);
        return " " + string.Join(' ', tokens) + " ";
    }

    /// <summary>Các từ của câu, còn nguyên dấu (chữ thường), cùng số lượng và thứ tự với Normalize (từ viết tắt đã được thay).</summary>
    public static string[] SurfaceTokens(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            sb.Append(char.IsLetterOrDigit(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark ? c : ' ');
        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => Normalize(t).Trim().Length > 0)
            .SelectMany(t => Normalize(t).Trim() is var n && Abbrev.ContainsKey(Bare(t)) ? n.Split(' ') : [t]).ToArray();
    }

    private static string Bare(string t) => new(t.Replace('đ', 'd').Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

    /// <summary>Từ không có dấu nào (kể cả đ).</summary>
    public static bool IsBare(string token) => Bare(token) == token;

    /// <summary>Hai từ (dạng FormD) giống nhau cả dấu; bỏ qua vị trí đặt dấu (hòa, hoà) và lỗi hỏi, ngã hay gặp (Quãng Trị).</summary>
    public static bool SameAccents(string a, string b) => AccentKey(a) == AccentKey(b);

    private static string AccentKey(string t)
    {
        var marks = t.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            .Select(c => c == '\u0303' ? '\u0309' : c).OrderBy(c => c);
        return new string(t.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()) + "|" + string.Concat(marks);
    }

    public static bool HasPhrase(string normalized, string phrase) => normalized.Contains(" " + phrase + " ");
}
