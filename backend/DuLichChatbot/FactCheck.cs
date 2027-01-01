using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Kiểm tra số liệu theo từng địa điểm, bổ sung cho AnswerGuard (AnswerGuard chỉ hỏi "con số này có trong dữ liệu không").
/// Lần chạy v1.8.2 và v1.8.4: Bảo tàng Anh bị ghi mở đến 21:00 (dữ liệu: 11PM) mà không bị chặn, vì 21:00 là giờ của một nơi khác trong cùng ngữ cảnh.
/// </summary>
public static class FactCheck
{
    /// <summary>Một mục có số liệu trong ngữ cảnh. Text: toàn bộ chữ của mục (giờ, giá, mô tả) dùng để đối chiếu.</summary>
    public sealed record Item(string Ten, List<string> Keys, string? Gio, string? Gia, string? DiaChi, string Text, bool TrongNuoc = false, string? NgayCapNhat = null);
    /// <summary>Raw: đoạn chữ sai trong câu trả lời; Message: lời giải thích gửi lại cho mô hình.</summary>
    public sealed record Problem(int Line, string Raw, string Message);

    private static readonly Regex Bracket = new(@"\[([^\[\]]*)\]\s*$", RegexOptions.Compiled);
    private static readonly Regex GioField = new(@"Giờ mở cửa:\s*([^;\]]*)", RegexOptions.Compiled);
    private static readonly Regex GiaField = new(@"Giá vé:\s*([^;\]]*)", RegexOptions.Compiled);
    private static readonly Regex HoursLine = new(@"mở cửa|đóng cửa|\bgiờ\s*:|giờ mở|nhận phòng|trả phòng|phục vụ từ", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Từ chung trong tên, không đủ để nhận ra một địa điểm
    private static readonly HashSet<string> Generic = new("museum palace temple hotel hostel national market restaurant house beach garden massage tower gallery centre center royal grand street guest resort central british london paris tokyo bangkok khach nuong thanh pho trung quang truong vuon quoc bien".Split(' '));

    public static List<Item> Items(TravelSnapshot s, string context, IReadOnlyCollection<int> usedIds)
    {
        var list = new List<Item>();
        var domestic = s.DiemDens.Where(d => d.QuocGia == "Việt Nam").Select(d => d.Id).ToHashSet();
        foreach (var x in s.CoSos)
            if (usedIds.Contains(x.DiemDenId) && TextUtil.Normalize(x.Ten).Trim().Contains(' ') && context.Contains("  - " + x.Ten + " (", StringComparison.Ordinal))
                list.Add(new(x.Ten, [TextUtil.Normalize(x.Ten).Trim()], x.GioMoCua, x.Gia, x.DiaChi, $"{x.GioMoCua} ; {x.Gia} ; {x.MoTa}", domestic.Contains(x.DiemDenId), x.NgayCapNhat));
        foreach (var x in s.DiaDiems)
        {
            if (!usedIds.Contains(x.DiemDenId)) continue;
            var gio = GioField.Match(x.MoTa); var gia = GiaField.Match(x.MoTa);
            list.Add(new(x.Ten, SourceAttribution.PlaceKeys(x.Ten).ToList(), gio.Success ? gio.Groups[1].Value : null,
                gia.Success ? gia.Groups[1].Value : null, null, x.MoTa + " ; " + x.LuuY));
        }
        return list;
    }

    /// <summary>Mọi số liệu sai trong câu trả lời: không có trong dữ liệu (AnswerGuard) hoặc có nhưng thuộc nơi khác.</summary>
    public static List<Problem> Find(string reply, string context, IReadOnlyList<Item> items)
    {
        var lines = reply.Split('\n');
        var found = new List<Problem>();
        for (var i = 0; i < lines.Length; i++)
            foreach (var (raw, msg) in AnswerGuard.Find(lines[i], context)) found.Add(new(i, raw, msg));

        List<Item> current = [];
        var underIntro = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var norm = TextUtil.Normalize(lines[i]);
            var named = items.Where(x => x.Keys.Any(k => TextUtil.HasPhrase(norm, k))).ToList();
            // Dòng con thụt vào ("  - Giờ mở cửa: ...") thuộc về mục ở dòng trên
            // và gạch đầu dòng ngay sau câu dẫn "Giờ mở cửa của Bảo tàng Anh (British Museum):" cũng vậy
            if (named.Count > 0) { current = named; underIntro = lines[i].TrimEnd(' ', '*').EndsWith(':'); }
            else if (lines[i].Trim().Length == 0 || !char.IsWhiteSpace(lines[i][0]) && !(underIntro && "-*•".Contains(lines[i][0]))) { current = []; underIntro = false; }
            if (current.Count == 0) continue;
            // Mục được gọi bằng tên rút gọn hoặc tên Việt trên cùng dòng ("pháo đài Amber" là "Amber Fort"): chấp nhận cả số liệu của mục đó
            var near = items.Where(x => !current.Contains(x) && x.Keys.Any(k => k.Split(' ').Any(w => w.Length >= 5 && !Generic.Contains(w) && TextUtil.HasPhrase(norm, w)))).ToList();
            var names = string.Join(", ", current.Select(x => x.Ten).Distinct());
            var allText = string.Join(" ; ", current.Concat(near).Select(x => x.Text));

            var hours = current.Where(x => x.Gio is not null && AnswerGuard.Clocks(x.Gio).Any()).ToList();
            if (hours.Count > 0 && HoursLine.IsMatch(lines[i]))
            {
                var ok = AnswerGuard.Clocks(allText).Select(c => c.Key).ToHashSet();
                foreach (var c in AnswerGuard.Clocks(lines[i]).Where(c => !ok.Contains(c.Key)))
                    found.Add(new(i, c.Raw, $"giờ {c.Raw} của {names} (dữ liệu ghi: {string.Join(" / ", hours.Select(x => x.Gio).Distinct())})"));
            }
            var prices = current.Where(x => x.Gia is not null && x.Gia.Any(char.IsDigit)).ToList();
            if (prices.Count > 0)
            {
                var ok = AnswerGuard.NumberKeys(allText);
                foreach (var m in AnswerGuard.Prices(lines[i]).Where(m => !ok.Contains(m.Key)))
                    found.Add(new(i, m.Raw, $"giá {m.Raw} của {names} (dữ liệu ghi: {string.Join(" / ", prices.Select(x => x.Gia).Distinct())})"));
            }
        }
        // Phép tính rõ ràng từ giá có trong dữ liệu ("2 vé × 150.000đ = 300.000đ", "tổng 250.000đ") không phải giá bịa
        found.RemoveAll(p => IsArithmetic(lines, p, context));
        return found.DistinctBy(p => (p.Line, p.Raw)).ToList();
    }

    private static readonly Regex SumLine = new(@"tổng|cộng|hết|chênh|×|\bx\b|\*\s?\d|=|cho \d+ (?:người|bé|vé)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Số tiền là tổng, hiệu hoặc bội số (theo số có ghi trong dòng) của các giá hợp lệ đã nêu ở dòng đó và 6 dòng trước.</summary>
    private static bool IsArithmetic(string[] lines, Problem p, string context)
    {
        if (!p.Message.StartsWith("giá ") || !SumLine.IsMatch(lines[p.Line])) return false;
        static long Value(string raw)
        {
            var m = Regex.Match(raw.ToLowerInvariant(), @"(\d+(?:[.,]\d+)*)\s*(\p{L}*)");
            if (!m.Success) return 0;
            var unit = m.Groups[2].Value switch { "triệu" or "tr" => "trieu", "nghìn" or "ngàn" or "k" => "k", _ => "d" };
            return QuestionParser.ToVnd(m.Groups[1].Value, unit);
        }
        var target = Value(p.Raw);
        if (target <= 0) return false;
        var ok = AnswerGuard.NumberKeys(context);
        var values = lines.Take(p.Line + 1).TakeLast(7).SelectMany(AnswerGuard.Prices).Where(x => ok.Contains(x.Key)).Select(x => Value(x.Raw)).Where(v => v > 0).Distinct().Take(5).ToList();
        if (values.Count == 0) return false;
        var factors = Regex.Matches(lines[p.Line], @"(?<![\d.,])\d{1,2}(?![\d.,]*\d|\s?(?:k|triệu|tr|nghìn|ngàn)\b)").Select(m => long.Parse(m.Value)).Where(x => x is > 0 and <= 30).Append(1).Distinct().ToList();
        // Tổng có hệ số: mỗi giá nhân với một số có ghi trong dòng (hoặc không dùng)
        var sums = new HashSet<long> { 0 };
        foreach (var v in values) foreach (var x in sums.ToList()) foreach (var f in factors) sums.Add(x + v * f);
        return sums.Contains(target) || values.Any(a => values.Any(b => a - b == target));
    }

    /// <summary>
    /// Bỏ riêng phần có số liệu sai (ngoặc đơn, rồi vế câu, rồi cả dòng) thay vì bỏ cả câu trả lời.
    /// Lần chạy v1.8.4: "Đi Huế nên ăn gì?" mất toàn bộ phần món ăn chỉ vì một con số. Trả về null nếu phần còn lại quá ngắn hoặc vẫn sai.
    /// </summary>
    public static string? Strip(string reply, string context, IReadOnlyList<Item> items)
    {
        for (var round = 0; round < 6; round++)
        {
            var problems = Find(reply, context, items);
            if (problems.Count == 0) break;
            var lines = reply.Split('\n').ToList();
            foreach (var g in problems.GroupBy(p => p.Line).OrderByDescending(g => g.Key))
            {
                var line = lines[g.Key];
                foreach (var raw in g.Select(p => p.Raw))
                {
                    if (!line.Contains(raw, StringComparison.Ordinal)) continue;
                    var cut = Regex.Replace(line, @"\s*\([^()]*\)", m => m.Value.Contains(raw, StringComparison.Ordinal) ? "" : m.Value);
                    if (cut.Contains(raw, StringComparison.Ordinal))
                    {
                        var parts = Regex.Split(cut, @"(?<=[;.!?])\s+");
                        // Vế bị bỏ nằm cuối câu: đổi dấu chấm phẩy trước đó thành dấu chấm
                        for (var k = 1; k < parts.Length; k++)
                            if (parts[k].Contains(raw, StringComparison.Ordinal) && parts[k].EndsWith('.') && parts[k - 1].EndsWith(';')) parts[k - 1] = parts[k - 1][..^1] + ".";
                        cut = parts.Length > 1 ? string.Join(" ", parts.Where(p => !p.Contains(raw, StringComparison.Ordinal))) : "";
                    }
                    line = cut;
                }
                line = Regex.Replace(line, @"[;,]\s*$", ".");
                if (line.Count(char.IsLetter) < 3) lines.RemoveAt(g.Key); else lines[g.Key] = line;
            }
            reply = string.Join("\n", lines);
        }
        reply = reply.Trim();
        return reply.Length >= 80 && Find(reply, context, items).Count == 0 ? reply : null;
    }

    // ---------- Địa chỉ không dấu ----------
    private static readonly Dictionary<char, string> Marks = new()
    {
        ['a'] = "aàáảãạăằắẳẵặâầấẩẫậ", ['e'] = "eèéẻẽẹêềếểễệ", ['i'] = "iìíỉĩị", ['o'] = "oòóỏõọôồốổỗộơờớởỡợ",
        ['u'] = "uùúủũụưừứửữự", ['y'] = "yỳýỷỹỵ", ['d'] = "dđ",
    };
    // Tên phố Hà Nội trong dữ liệu viết không dấu, đã biết chắc cách viết đúng
    private static readonly Dictionary<string, string> KnownStreets = new() { ["bat su"] = "Bát Sứ", ["tho xuong"] = "Thọ Xương", ["ngo huyen"] = "Ngõ Huyện" };
    private static TravelSnapshot? _corpusOf;
    private static string _corpus = "";

    /// <summary>
    /// Địa chỉ trong dữ liệu viết không dấu ("14 Bat Su") mà mô hình tự đoán dấu ("14 Bát Sủ"): trả về đúng chữ của dữ liệu,
    /// trừ khi tên có dấu đó xuất hiện ở nơi khác trong dữ liệu. Ba lần chạy liên tiếp câu 46 đều có tên đường đoán sai.
    /// </summary>
    public static string FixAddresses(string reply, TravelSnapshot s, IReadOnlyList<Item> items)
    {
        if (!ReferenceEquals(_corpusOf, s))
        {
            _corpus = string.Join("\n", s.CoSos.Select(x => x.DiaChi + " " + x.MoTa).Concat(s.DiaDiems.Select(x => x.MoTa))).ToLowerInvariant()
                      + "\n" + string.Join("\n", KnownStreets.Values).ToLowerInvariant();
            _corpusOf = s;
        }
        reply = reply.Normalize();
        foreach (var (item, seg) in items.Where(x => x.DiaChi is not null && x.TrongNuoc).SelectMany(x => Regex.Split(x.DiaChi!, @"[,&(;/)]").Select(p => (x, p))))
        {
            var t = Regex.Replace(seg.Trim(), @"\s+(?:st|str|street|rd|road)\.?$", "", RegexOptions.IgnoreCase);
            var name = Regex.Match(t, @"^(\d[\w\-]*)\s+([A-Za-z][A-Za-z ]+)$");
            if (!name.Success || !name.Groups[2].Value.Trim().Contains(' ')) continue;
            var number = name.Groups[1].Value;
            var right = number + " " + (KnownStreets.GetValueOrDefault(name.Groups[2].Value.ToLowerInvariant()) ?? name.Groups[2].Value);
            var pattern = @"(?<!\w)" + string.Concat(t.Select(c => Marks.TryGetValue(char.ToLowerInvariant(c), out var v) ? $"[{v}]" : c == ' ' ? @"\s+" : Regex.Escape(c.ToString()))) + @"(?!\w)";
            reply = Regex.Replace(reply, pattern, m =>
            {
                var street = Regex.Replace(m.Value, @"^\d[\w\-]*\s+", "").ToLowerInvariant();
                return street.All(char.IsAscii) || _corpus.Contains(street, StringComparison.Ordinal) ? m.Value : right;
            }, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            // Đúng số nhà nhưng sai hẳn tên đường ("28-38 Thợ Nhuộm" trong khi dữ liệu là "28-38 Tho Xuong"): chỉ sửa trong phần nói về chính cơ sở đó
            var words = name.Groups[2].Value.Split(' ').Length;
            var lines = reply.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (!item.Keys.Any(k => TextUtil.HasPhrase(TextUtil.Normalize(lines[i]), k))) continue;
                for (var j = i; j < lines.Length && (j == i || lines[j].Length > 0 && char.IsWhiteSpace(lines[j][0])); j++)
                    lines[j] = Regex.Replace(lines[j], @"(?<![\w\-])" + Regex.Escape(number) + @"((?:\s+\p{Lu}\p{L}*){" + words + "})(?!\\w)",
                        m => TextUtil.Normalize(m.Groups[1].Value) == TextUtil.Normalize(name.Groups[2].Value) ? m.Value : right);
            }
            reply = string.Join("\n", lines);
        }
        return reply;
    }

    private static readonly Regex UpdatedOn = new(@"(?<=cập nhật[^\d\n]{0,25})(?:\d{4}-\d{1,2}-\d{1,2}|\d{1,2}/\d{1,2}/\d{4})(?!\d)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static DateTime? Date(string? t) => DateTime.TryParseExact(t, ["yyyy-M-d", "d/M/yyyy"], System.Globalization.CultureInfo.InvariantCulture, 0, out var d) ? d : null;

    /// <summary>
    /// Ngày cập nhật ghi sai (dữ liệu 2023-01-22, câu trả lời ghi 22/01/2022): sửa theo dữ liệu.
    /// Chỉ sửa dòng nói về đúng một cơ sở và có đúng một ngày, để không gán nhầm ngày của nơi khác.
    /// </summary>
    public static string FixUpdateDates(string reply, IReadOnlyList<Item> items)
    {
        var lines = reply.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (UpdatedOn.Matches(lines[i]) is not { Count: 1 } found) continue;
            var norm = TextUtil.Normalize(lines[i]);
            var named = items.Where(x => x.Keys.Any(k => TextUtil.HasPhrase(norm, k))).OrderByDescending(x => x.Keys[0].Length).ToList();
            // "Chandee Massage - Sukhumvit 39" chứa luôn tên "Chandee Massage": lấy tên dài nhất, các tên khác phải nằm trong tên đó
            if (named.Count == 0 || named.Any(x => x.NgayCapNhat is null) || named.Skip(1).Any(x => !TextUtil.HasPhrase($" {named[0].Keys[0]} ", x.Keys[0]))) continue;
            if (Date(named[0].NgayCapNhat) is not { } right || Date(found[0].Value) is not { } said || said == right) continue;
            lines[i] = UpdatedOn.Replace(lines[i], found[0].Value.Contains('/') ? $"{right:dd}/{right:MM}/{right:yyyy}" : named[0].NgayCapNhat!);
        }
        return string.Join("\n", lines);
    }

    private static readonly Dictionary<string, string> Countries = new()
    {
        ["Japan"] = "Nhật Bản", ["South Korea"] = "Hàn Quốc", ["Korea"] = "Hàn Quốc", ["China"] = "Trung Quốc", ["Thailand"] = "Thái Lan",
        ["India"] = "Ấn Độ", ["Laos"] = "Lào", ["Cambodia"] = "Campuchia", ["Taiwan"] = "Đài Loan", ["France"] = "Pháp", ["Italy"] = "Ý",
    };
    /// <summary>"Tokyo (Japan)" thành "Tokyo (Nhật Bản)".</summary>
    public static string VietnameseCountries(string reply) =>
        Regex.Replace(reply, @"\((" + string.Join("|", Countries.Keys) + @")\)", m => $"({Countries[m.Groups[1].Value]})");

    // Câu mở đầu nói rõ chưa có dữ liệu về nơi khách hỏi (mô hình đôi khi quên thêm dấu hiệu [[CHUA_CO_THONG_TIN]])
    private static readonly Regex NoDataOpening = new(@"^[^.!?\n]*(?:chưa|không) (?:có|ghi nhận|tìm thấy)(?: được)? (?:trong|dữ liệu|thông tin)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    public static bool SaysNoData(string reply) => NoDataOpening.IsMatch(reply.TrimStart());

    // Mô hình đôi khi chép cả phần ghi chú trong ngữ cảnh: "Thảo Cầm Viên [giải trí; khu vực Quận 1; khoảng 2 giờ; hợp buổi sáng]"
    private static readonly Regex GhiChuNoiBo = new(@"[ \t]*\[[^\[\]\n]*(?:khu vực |khoảng [\d.,]+ giờ|ưu tiên \d|hợp buổi|buổi nào cũng được)[^\[\]\n]*\](?!\()", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    // "Ngày 1 (dành trọn ngày; khu vực Mỹ Đức (cách khoảng 60 km))": chỉ giữ tên khu vực
    private static readonly Regex NgoacNgay = new(@"(?<=Ngày \d+[^\n(]{0,40})\((?:trong thành phố|(?:đi )?xa trung tâm|dành trọn ngày|trong và ngoài trung tâm); khu vực ((?:[^()\n]|\([^()\n]*\))*)\)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    // "- **Tên quán**: địa chỉ | This excellent restaurant serves...": mô tả tiếng Anh chép từ dữ liệu. Dòng bảng (mở đầu bằng |) thì để nguyên
    private static readonly Regex DuoiTiengAnh = new(@"(?m)(?<=^[^|\n]+)[ \t]*\|[ \t]*(?=[^|\n]*\b(?:the|is|are|and|with|of|this|for)\b)[\x20-\x7B’‘“”–—…é]{25,}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    public static string BoGhiChuNoiBo(string reply) => DuoiTiengAnh.Replace(NgoacNgay.Replace(GhiChuNoiBo.Replace(reply, ""), "($1)"), "");

    private static readonly Regex Bold = new(@"\*\*([^*\n]+?)\*\*", RegexOptions.Compiled);
    private static readonly Regex FirstSentence = new(@"^[^.!?\n]*[.!?]?", RegexOptions.Compiled);

    /// <summary>
    /// Câu trả lời "chưa có dữ liệu về nơi này" chỉ được gợi ý nơi có trong dữ liệu. Mô hình đôi khi gợi ý nơi nó tự biết
    /// (hỏi Tashkent thì gợi ý Almaty): khi đó viết lại phần gợi ý, giữ nơi đúng và bù bằng nơi đẹp trong tháng này.
    /// </summary>
    public static string OnlyKnownSuggestions(string reply, string question, TravelSnapshot s, int month)
    {
        var asked = TextUtil.Normalize(question);
        var names = s.DiemDens.SelectMany(d => d.Ten.Split('(', ')').Append(d.QuocGia)).Concat(s.TenGois.Select(t => t.CachGoi))
            .Select(t => TextUtil.Normalize(t).Trim()).Where(t => t.Length > 1).ToHashSet();
        var bold = Bold.Matches(reply).Select(m => m.Groups[1].Value.Trim()).Distinct()
            .Select(t => (Text: t, Key: TextUtil.Normalize(t).Trim())).Where(x => x.Key.Length > 0 && !TextUtil.HasPhrase(asked, x.Key)).ToList();
        bool Known(string key) => names.Any(n => TextUtil.HasPhrase($" {key} ", n) || TextUtil.HasPhrase($" {n} ", key));
        if (bold.All(x => Known(x.Key))) return reply;
        var keep = bold.Where(x => Known(x.Key)).Select(x => x.Text).Take(3).ToList();
        var best = s.Thangs.Where(t => t.Thang == month && t.MucDo == 3).Select(t => t.DiemDenId).ToHashSet();
        keep.AddRange(s.DiemDens.Where(d => best.Contains(d.Id) && !keep.Any(k => TextUtil.HasPhrase($" {TextUtil.Normalize(k).Trim()} ", TextUtil.Normalize(d.Ten.Split('(')[0]).Trim())))
            .OrderByDescending(d => d.PhamVi == "nuoc_ngoai").ThenBy(d => d.Id).Select(d => d.Ten).Take(3 - keep.Count));
        return FirstSentence.Match(reply.TrimStart()).Value + " Bạn có muốn đổi sang " + string.Join(", ", keep.SkipLast(1).Select(k => $"**{k}**"))
            + (keep.Count > 1 ? " hoặc " : "") + $"**{keep[^1]}** không?";
    }
}
