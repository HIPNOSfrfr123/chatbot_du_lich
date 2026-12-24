using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Lớp kiểm tra sau khi LLM trả lời: giá tiền, số điện thoại và giờ mở cửa trong câu trả lời phải có trong khối DỮ LIỆU DU LỊCH.
/// Dữ liệu nhóm biên soạn không có giá; dữ liệu lấy từ Wikivoyage có giá kèm ngày cập nhật. Giá không có trong dữ liệu bị coi là không có căn cứ:
/// mô hình được yêu cầu viết lại, viết lại vẫn sai thì câu trả lời bị thay bằng câu an toàn.
/// </summary>
public static class AnswerGuard
{
    private static readonly Regex Money = new(
        @"(?:\$\s?\d[\d.,]*|\d[\d.,]*\s?(?:(?-i:đ)\b(?!\.)|đồng|vnđ|vnd|usd|đô|\$|k\b|nghìn|ngàn|triệu|tr\b|baht|bạt|yên|yen|won|sgd|ringgit|rm\b|tệ))",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex PriceField = new(@"(?:giá|giá vé|price)\s*:\s*([^;\)\]\n]*)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Number = new(@"\d[\d.,]*", RegexOptions.Compiled);

    // Khóa số của một giá: bỏ dấu phân cách, ví dụ "1.500.000đ" -> "1500000", "$10" và "10 USD" -> "10"
    private static string Key(string s) => Regex.Replace(Number.Match(s).Value, @"[.,]", "").TrimStart('0');

    /// <summary>Các số tiền trong một đoạn: khóa số và nguyên văn.</summary>
    public static IEnumerable<(string Key, string Raw)> Prices(string s) => Money.Matches(s).Select(m => (Key(m.Value), m.Value.Trim()));
    public static HashSet<string> NumberKeys(string s) => Number.Matches(s).Select(m => Key(m.Value)).ToHashSet();

    private static List<string> Amounts(string s) =>
        Money.Matches(s).Select(m => Regex.Replace(m.Value.ToLowerInvariant(), @"\s+", "")).Distinct().ToList();

    // Số điện thoại: bắt đầu bằng + hoặc 0, có 9 đến 13 chữ số. So khớp theo 8 chữ số cuối ("+84 226 3888 999" = "0226 3888 999").
    private static readonly Regex Phone = new(@"(?<![\w.,])(?:\+\d|0)[\d\s.\-()]{7,18}\d", RegexOptions.Compiled);
    private static IEnumerable<string> PhoneKeys(string s) => Phone.Matches(s)
        .Select(m => Regex.Replace(m.Value, @"\D", "")).Where(d => d.Length is >= 9 and <= 13).Select(d => d[^8..]);

    // Giờ: "06:30", "6h30", "8h", "18 giờ 30", "9AM", "5:30 pm". Khóa chuẩn hóa về "H:MM" theo 24 giờ.
    private static readonly Regex Clock24 = new(@"\b(\d{1,2})(?::(\d{2})\b|h(\d{2})?\b| giờ (\d{2})\b)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Clock12 = new(@"\b(\d{1,2})(?::(\d{2}))?\s*(am|pm)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    // "2 giờ chiều", "8h tối", "6h30 sáng"
    private static readonly Regex ClockVi = new(@"\b(\d{1,2})\s*(?:h|giờ)\s*(\d{2})?\s*(sáng|trưa|chiều|tối)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    // "noon", "midnight" trong dữ liệu tiếng Anh (500 mục): mô hình viết 12:00, 24:00 là đúng, không được chặn
    private static readonly Regex Noon = new(@"\b(?:12\s*)?noon\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Midnight = new(@"\b(?:12\s*)?(?:midnight|nửa đêm)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static IEnumerable<string> ClockKeys(string s) => Clocks(s).Select(c => c.Key);
    /// <summary>Các mốc giờ trong một đoạn: khóa "H:MM" theo 24 giờ (24:00 ghi là 0:00) và nguyên văn.</summary>
    public static List<(string Key, string Raw)> Clocks(string s)
    {
        var keys = new List<(string Key, string Raw)>();
        foreach (Match m in Noon.Matches(s)) keys.Add(("12:00", m.Value));
        foreach (Match m in Midnight.Matches(s)) keys.Add(("0:00", m.Value));
        foreach (Match m in Clock12.Matches(s))
        {
            var h = int.Parse(m.Groups[1].Value) % 12 + (m.Groups[3].Value.Equals("pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0);
            var min = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
            if (min < 60) keys.Add(($"{h}:{min:00}", m.Value));
        }
        foreach (Match m in ClockVi.Matches(s))
        {
            var h = int.Parse(m.Groups[1].Value);
            var part = m.Groups[3].Value.ToLowerInvariant();
            if ((part is "chiều" or "tối") && h < 12) h += 12;
            var min = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
            if (h <= 24 && min < 60) keys.Add(($"{h % 24}:{min:00}", m.Value));
        }
        foreach (Match m in Clock24.Matches(ClockVi.Replace(Clock12.Replace(s, " "), " ")))
        {
            var h = int.Parse(m.Groups[1].Value);
            var mm = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Success ? m.Groups[4].Value : "0";
            var min = int.Parse(mm);
            if (h <= 24 && min < 60) keys.Add(($"{h % 24}:{min:00}", m.Value));
        }
        return keys;
    }
    // Chỉ kiểm tra giờ trong câu nói về giờ mở cửa (giờ gợi ý như "xuất phát lúc 5h30 để ngắm bình minh" không bị chặn)
    private static readonly Regex HoursSentence = new(@"[^.\n]*(?:mở cửa|đóng cửa|giờ mở|giờ hoạt động|giờ làm việc|hoạt động từ|phục vụ từ|opening)[^.\n]*",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Trả về giá tiền, số điện thoại, giờ mở cửa trong câu trả lời không có trong dữ liệu (rỗng = hợp lệ).
    /// Giá trích từ dữ liệu Wikivoyage (trường "giá:"/"Giá vé:") được chấp nhận nếu cùng con số, dù viết đơn vị khác.</summary>
    public static List<string> Check(string reply, string context) => Find(reply, context).Select(p => p.Message).Distinct().ToList();

    /// <summary>Như Check, kèm nguyên văn phần sai để có thể bỏ riêng phần đó.</summary>
    public static List<(string Raw, string Message)> Find(string reply, string context)
    {
        var ctxKeys = Amounts(context).Select(Key).ToHashSet();
        foreach (Match f in PriceField.Matches(context))
            foreach (Match n in Number.Matches(f.Groups[1].Value)) ctxKeys.Add(Key(n.Value));
        var problems = Prices(reply).Where(p => !ctxKeys.Contains(p.Key)).Select(p => (p.Raw, "giá " + p.Raw)).ToList();

        var ctxPhones = PhoneKeys(context).ToHashSet();
        problems.AddRange(Phone.Matches(reply).Select(m => m.Value.Trim())
            .Where(v => PhoneKeys(v).Any(k => !ctxPhones.Contains(k))).Distinct().Select(v => (v, "số điện thoại " + v)));

        var ctxClocks = ClockKeys(context).ToHashSet();
        foreach (Match sentence in HoursSentence.Matches(reply))
            problems.AddRange(Clocks(sentence.Value).Where(k => !ctxClocks.Contains(k.Key)).Select(k => (k.Raw, "giờ " + k.Raw)));
        return problems.Distinct().ToList();
    }
}
