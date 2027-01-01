using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Ghi nguồn cho dữ liệu giấy phép mở (Wikivoyage, CC BY-SA) do code làm, không để mô hình tự viết:
/// mô hình dễ gắn nhầm "Nguồn: Wikivoyage" cho điểm đến nhóm tự biên soạn (lần chạy test thứ 2: Sa Pa, Đà Nẵng, Đà Lạt, Sài Gòn).
/// 1) Xóa mọi dòng ghi nguồn Wikivoyage do mô hình tự thêm.
/// 2) Nếu câu trả lời nhắc tên điểm đến có nguồn Wikivoyage thì thêm đúng một dòng ghi nguồn liệt kê các điểm đó.
/// </summary>
public static class SourceAttribution
{
    private static readonly Regex ModelSourceLine = new(
        @"^[\s\-\*_>]*(?:(?:nguồn|nguon|source)\b[^\n]*wikivoyage|(?:nguồn|nguon|source)\s*:|địa chỉ, bản đồ: ©)[^\n]*$\n?",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Multiline);

    /// <summary>Xóa dòng ghi nguồn mô hình tự viết hoặc chép lại từ câu trả lời trước; code sẽ thêm dòng đúng.</summary>
    public static string BoDongNguon(string reply) => ModelSourceLine.Replace(reply, "").TrimEnd();

    public static string Apply(string reply, TravelSnapshot snapshot, string? context = null, IReadOnlyCollection<int>? usedDestinationIds = null)
        => ApplyWithLinks(reply, snapshot, context, usedDestinationIds).Text;

    private static string LicenseUrl(string license) => license.Contains("3.0")
        ? "https://creativecommons.org/licenses/by-sa/3.0/" : "https://creativecommons.org/licenses/by-sa/4.0/";

    // Bản dữ liệu và giấy phép theo nguồn: 5 = listings 2016 (CC BY-SA 3.0); 2, 3, 4 = bản tháng 12/2026 (CC BY-SA 4.0)
    private static (string Ban, string License) CoSoSource(int nguonId) => nguonId == 5
        ? ("bản xuất năm 2016", "CC BY-SA 3.0") : ("bản tháng 12/2026", "CC BY-SA 4.0");

    /// <summary>
    /// Dòng ghi nguồn cho phần nhóm tự biên soạn (kèm mã bản ghi để tra lại trong CSDL). Chỉ gọi khi khách hỏi về điểm đến, quốc gia, tháng hoặc sở thích.
    /// Điểm đến phải có nội dung trong ngữ cảnh và được nhắc tên; hỏi tiếp về một nơi mà câu trả lời không nhắc lại tên thì vẫn ghi nơi đó.
    /// </summary>
    public static string? TuBienSoan(string reply, TravelSnapshot snapshot, IReadOnlyCollection<int> usedDestinationIds)
    {
        var norm = TextUtil.Normalize(reply);
        var used = snapshot.DiemDens.Where(d => usedDestinationIds.Contains(d.Id)).ToList();
        var hits = used.Where(d => Keys(d).Any(k => TextUtil.HasPhrase(norm, k))).ToList();
        if (hits.Count == 0 && used.Count == 1) hits = used;
        hits = hits.Where(d => d.NguonId is 1 or 3 or 5).ToList();   // 3, 5: tổng quan, món ăn, lưu trú do nhóm viết, địa điểm từ Wikivoyage
        return hits.Count == 0 ? null : "Nguồn: dữ liệu nhóm tự biên soạn" + (CamNang(norm, snapshot, usedDestinationIds) ? " và cẩm nang 34 tỉnh thành do nhóm cung cấp, xác nhận" : "") + ", mã " + string.Join(", ", hits.Take(8).Select(d => $"diem_den:{d.Id} ({d.Ten})")) + ".";
    }

    /// <summary>Câu trả lời có nhắc địa điểm lấy từ cẩm nang (nguon_id 6) không.</summary>
    private static bool CamNang(string norm, TravelSnapshot snapshot, IReadOnlyCollection<int> used) =>
        snapshot.DiaDiems.Any(x => x.NguonId == 6 && used.Contains(x.DiemDenId) && PlaceKeys(x.Ten).Any(k => k.Length >= 6 && TextUtil.HasPhrase(norm, k)));

    /// <summary>Thêm dòng ghi nguồn vào câu trả lời và trả về danh sách liên kết nguồn để giao diện hiển thị link bấm được.</summary>
    public static (string Text, List<SourceLink> Links) ApplyWithLinks(string reply, TravelSnapshot snapshot, string? context = null,
        IReadOnlyCollection<int>? usedDestinationIds = null)
    {
        var cleaned = ModelSourceLine.Replace(reply, "").TrimEnd();
        var norm = TextUtil.Normalize(cleaned);
        // Mục có giá, giờ, điện thoại được trích (kể cả khi mô hình gọi bằng tên khác) cũng phải có dòng ghi nguồn
        var quotedNames = new HashSet<string>(StringComparer.Ordinal);
        var dateNote = DateNote(cleaned, snapshot, context, usedDestinationIds, quotedNames);
        var links = new List<SourceLink>();
        var tenById = snapshot.DiemDens.ToDictionary(d => d.Id, d => d.Ten);
        var hits = snapshot.DiemDens
            .Where(d => !string.IsNullOrWhiteSpace(d.NguonUrl) && (usedDestinationIds is null || usedDestinationIds.Contains(d.Id))
                        && Keys(d).Any(k => TextUtil.HasPhrase(norm, k)))
            .ToList();
        // Cơ sở tham khảo (nhà hàng, khách sạn, tour...) được nhắc tên trong câu trả lời.
        // Chỉ xét cơ sở đã đưa vào ngữ cảnh lần này (dòng "  - Tên ("), tránh trùng tên chung như "Massage" ở điểm đến khác.
        var coSoHits = snapshot.CoSos
            .Where(x => context is null || context.Contains("  - " + x.Ten + " (", StringComparison.Ordinal))
            .Where(x => tenById.ContainsKey(x.DiemDenId) && (x.Ten.Length >= 5 && TextUtil.HasPhrase(norm, TextUtil.Normalize(x.Ten).Trim())
                        || quotedNames.Contains(x.Ten) && (usedDestinationIds is null || usedDestinationIds.Contains(x.DiemDenId))))
            .GroupBy(x => x.DiemDenId).Select(g => g.First()).ToList();
        // Địa điểm có nguồn riêng khác nguồn của điểm đến (bổ sung 12/2026 từ Wikivoyage tiếng Việt hoặc tiếng Anh) được nhắc tên
        var destUrl = snapshot.DiemDens.ToDictionary(d => d.Id, d => d.NguonUrl);
        var destNguon = snapshot.DiemDens.ToDictionary(d => d.Id, d => d.NguonId);
        var rowHits = snapshot.DiaDiems
            .Where(x => !string.IsNullOrWhiteSpace(x.NguonUrl)
                        && (x.NguonUrl != destUrl.GetValueOrDefault(x.DiemDenId) || x.NguonId != destNguon.GetValueOrDefault(x.DiemDenId))
                        && (usedDestinationIds is null || usedDestinationIds.Contains(x.DiemDenId))
                        && (PlaceKeys(x.Ten).Any(k => TextUtil.HasPhrase(norm, k)) || quotedNames.Contains(x.Ten)))
            .ToList();
        // Mô hình dùng giá, giờ trong mục cơ sở tham khảo nhưng gọi bằng tên tiếng Việt ("Đại Nội" thay vì "Imperial Citadel"):
        // câu trả lời có chữ "Wikivoyage" mà không khớp tên nào thì ghi nguồn cho các điểm đến có nội dung trong ngữ cảnh
        // (điểm đến có nguồn Wikivoyage thì dùng dòng ghi nguồn của điểm đến, còn lại dùng dòng cơ sở tham khảo)
        if (coSoHits.Count == 0 && hits.Count == 0 && rowHits.Count == 0 && context is not null && usedDestinationIds is not null && TextUtil.HasPhrase(norm, "wikivoyage"))
        {
            var used = snapshot.DiemDens.Where(d => usedDestinationIds.Contains(d.Id)).ToList();
            hits = used.Where(d => !string.IsNullOrWhiteSpace(d.NguonUrl)).ToList();
            var withCoSo = used.Where(d => string.IsNullOrWhiteSpace(d.NguonUrl)
                            && context.Contains("### CƠ SỞ THAM KHẢO TẠI " + d.Ten.ToUpperInvariant() + " (", StringComparison.Ordinal))
                .Select(d => d.Id).ToHashSet();
            coSoHits = snapshot.CoSos.Where(x => withCoSo.Contains(x.DiemDenId)).GroupBy(x => x.DiemDenId).Select(g => g.First()).ToList();
        }
        var coSoLines = coSoHits.GroupBy(x => CoSoSource(x.NguonId))
            .Select(g =>
            {
                foreach (var x in g)
                    links.Add(new SourceLink("Cơ sở tham khảo tại " + tenById.GetValueOrDefault(x.DiemDenId, ""), x.NguonUrl, g.Key.License, LicenseUrl(g.Key.License)));
                return "Thông tin nhà hàng, khách sạn, cơ sở dịch vụ, giá, giờ mở cửa của " +
                       string.Join(", ", g.Select(x => tenById.GetValueOrDefault(x.DiemDenId, ""))) +
                       $" lấy từ Wikivoyage (các cộng tác viên Wikivoyage, {g.Key.Ban}), giấy phép {g.Key.License}; có thể đã thay đổi, hãy kiểm tra lại trước khi đi.";
            }).ToList();
        var rowLines = rowHits.GroupBy(x => x.NguonId)
            .Select(g => "Thông tin về " + string.Join(", ", g.Select(x => x.Ten).Distinct()) +
                         (g.Key == 4 ? " trích từ Wikivoyage tiếng Việt" : " phỏng dịch từ Wikivoyage tiếng Anh") +
                         $" (các cộng tác viên Wikivoyage, {CoSoSource(g.Key).Ban}), giấy phép {CoSoSource(g.Key).License}.")
            .ToList();
        // Mỗi nguồn một dòng: bài phỏng dịch (nguồn 2) và địa điểm tham quan phỏng dịch từ listings (nguồn 3: bản 12/2026, nguồn 5: bản 2016)
        var lines = hits.GroupBy(d => d.NguonId)
            .Select(g => g.Key is 3 or 5
                ? "Địa điểm tham quan của " + string.Join(", ", g.Select(d => d.Ten)) +
                  $" phỏng dịch từ Wikivoyage (các cộng tác viên Wikivoyage, {CoSoSource(g.Key).Ban}), giấy phép {CoSoSource(g.Key).License}."
                : "Nguồn: Wikivoyage, các cộng tác viên Wikivoyage, giấy phép " + (g.First().GiayPhep ?? "CC BY-SA 4.0") + " (phỏng dịch): " +
                  string.Join(", ", g.Select(d => d.Ten)) + ".")
            .ToList();
        foreach (var d in hits) links.Insert(0, new SourceLink(d.Ten, d.NguonUrl!, d.GiayPhep ?? "CC BY-SA 4.0", LicenseUrl(d.GiayPhep ?? "4.0")));
        foreach (var x in rowHits.DistinctBy(x => x.NguonUrl))
            links.Add(new SourceLink(x.Ten, x.NguonUrl!, CoSoSource(x.NguonId).License, LicenseUrl(CoSoSource(x.NguonId).License)));
        var all = dateNote.Concat(lines).Concat(rowLines).Concat(coSoLines).ToList();
        // Đã trích giá, giờ, điện thoại thì luôn có lời nhắc kiểm tra lại, không phụ thuộc mô hình (lần chạy v1.8.3: câu 46, 48, 53 thiếu)
        if (quotedNames.Count > 0 && !all.Any(l => l.Contains("kiểm tra lại")) && !cleaned.Contains("kiểm tra lại", StringComparison.OrdinalIgnoreCase))
            all.Add("Giá, giờ mở cửa, điện thoại có thể đã thay đổi, hãy kiểm tra lại trước khi đi.");
        if (all.Count == 0) return (cleaned, links);
        return (cleaned + "\n\n" + string.Join("\n", all), links.DistinctBy(l => l.Url + "|" + l.Label).ToList());
    }

    // ---------- Ngày cập nhật của giá, giờ, điện thoại được trích ----------
    // Lần chạy Gemini v1.7: mô hình gộp mọi khách sạn Sa Pa thành "theo bản tháng 12/2026" dù dữ liệu ghi cập nhật 2017, 2018.
    // Code tự thêm một dòng nêu đúng ngày cập nhật của từng mục mà câu trả lời đã trích giá, giờ hoặc điện thoại
    // (số liệu nằm cùng dòng hoặc dòng ngay sau tên mục) nhưng chưa ghi đúng năm cập nhật.
    private static readonly Regex NumTok = new(@"\d+(?:[.,:]\d+)*", RegexOptions.Compiled);
    private static readonly Regex BracketSrc = new(@"\((Wikivoyage[^()]*)\)\]\s*$", RegexOptions.Compiled);
    private static readonly Regex BracketDate = new(@"(?:cập nhật|bản ngày(?: mục sửa)?) (\d{4}-\d{2}-\d{2}|\d{1,2}/\d{1,2}/\d{4})", RegexOptions.Compiled);

    private static HashSet<string> Nums(string? s)
    {
        var set = new HashSet<string>();
        if (string.IsNullOrEmpty(s)) return set;
        foreach (Match m in NumTok.Matches(s))
        {
            var parts = m.Value.Replace(".", "").Replace(",", "").Split(':').Select(p => p.TrimStart('0') is "" ? "0" : p.TrimStart('0')).ToList();
            var t = string.Join(":", parts);
            if (t.Replace(":", "").Length >= 2) set.Add(t);
            if (parts.Count > 1) foreach (var p in parts) if (p.Length >= 2) set.Add(p);   // "07:30" khớp cả "7h30"
        }
        return set;
    }

    // Dòng thật sự nêu giá, giờ mở cửa hoặc điện thoại. Lần chạy v1.8.2: số tháng, thời lượng ("tháng 10, 11", "khoảng 1.5 giờ", "vĩ tuyến 17")
    // bị nhầm là giá, giờ nên thêm dòng ngày cập nhật thừa (Trung Quốc, Úc, Quảng Trị).
    private static readonly Regex FactLine = new(
        @"\d{1,2}[:h]\d{2}|\d\s?h\b|mở cửa|đóng cửa|\bgiá\b|\bvé\b|điện thoại|\bgọi\b|\+\d|[$€£¥₹₩฿]|\d\s?(?:đ\b|k\b|đồng|nghìn|triệu|vnđ|vnd|usd|eur|baht|thb|bạt|yên|won|rm\b|myr|sgd|hkd|mop|twd|kip|riel|rupee|inr|rp\b|idr|php|peso|tệ|cny|rmb|franc|chf|aud|nzd|cad|gbp|bảng)|(?:usd|rm|rs\.?|rp|hk|nt|us)\s?\$?\s?\d",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static string ShowDate(string d)
    {
        var m = Regex.Match(d, @"^(\d{4})-(\d{1,2})(?:-(\d{1,2}))?$");
        if (!m.Success) return d;
        return (m.Groups[3].Success ? m.Groups[3].Value.PadLeft(2, '0') + "/" : "") + m.Groups[2].Value.PadLeft(2, '0') + "/" + m.Groups[1].Value;
    }

    private static readonly Regex PhoneLike = new(@"\+?\d[\d \-.()]{6,}\d", RegexOptions.Compiled);
    private static HashSet<string> Phones(string? s) => string.IsNullOrEmpty(s) ? [] :
        PhoneLike.Matches(s).Select(m => Regex.Replace(m.Value, @"\D", "")).Where(d => d.Length >= 8).ToHashSet();

    public static List<string> DateNote(string reply, TravelSnapshot snapshot, string? context, IReadOnlyCollection<int>? usedDestinationIds,
        ISet<string>? quotedNames = null)
    {
        var lines = reply.Split('\n');
        var normLines = lines.Select(TextUtil.Normalize).ToArray();
        var lineNums = lines.Select(l => FactLine.IsMatch(l) ? Nums(l) : []).ToArray();
        var linePhones = lines.Select(Phones).ToArray();
        // Ứng viên: cơ sở tham khảo có trong ngữ cảnh và địa điểm có phần [ ] lấy từ Wikivoyage của các điểm đến đang dùng
        var cands = new List<(string Ten, List<string> Keys, HashSet<string> Facts, HashSet<string> Strong, string? Date)>();
        foreach (var x in snapshot.CoSos)
        {
            if (context is not null && !context.Contains("  - " + x.Ten + " (", StringComparison.Ordinal)) continue;
            if (usedDestinationIds is not null && !usedDestinationIds.Contains(x.DiemDenId)) continue;
            var facts = $"{x.Gia} {x.GioMoCua} {x.DienThoai}";
            // Tên một từ ("Diving") dễ trùng một phần tên khác: chỉ nhận ra qua số điện thoại, số tiền
            var keys = x.Ten.Trim().Contains(' ') ? new List<string> { TextUtil.Normalize(x.Ten).Trim() } : [];
            cands.Add((x.Ten, keys, Nums(facts), Phones(x.DienThoai), x.NgayCapNhat));
        }
        foreach (var x in snapshot.DiaDiems)
        {
            if (usedDestinationIds is not null && !usedDestinationIds.Contains(x.DiemDenId)) continue;
            var b = x.MoTa.StartsWith('[') ? 0 : x.MoTa.LastIndexOf(" [", StringComparison.Ordinal);
            var src = BracketSrc.Match(x.MoTa);
            if (b < 0 || !src.Success || src.Index < b) continue;
            var dm = BracketDate.Match(src.Groups[1].Value);
            var facts = x.MoTa[b..src.Index];
            cands.Add((x.Ten, PlaceKeys(x.Ten).ToList(), Nums(facts), Phones(facts), dm.Success ? dm.Groups[1].Value : null));
        }
        // Số tiền từ 5 chữ số chỉ dùng để nhận ra mục khi không ai khác có cùng số đó
        var moneyCount = cands.SelectMany(c => c.Facts.Where(t => !t.Contains(':') && t.Length >= 5).Distinct()).GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
        // Số cũng xuất hiện trong mô tả của mục khác thì không dùng để nhận ra mục
        // (lần chạy v1.8.4, câu 42: "30,000 - 60,000 dong" của quán Hông Thùy bị gán cho Blind Massage)
        var descNums = snapshot.CoSos.Where(x => context is not null && (usedDestinationIds is null || usedDestinationIds.Contains(x.DiemDenId))
                && context.Contains("  - " + x.Ten + " (", StringComparison.Ordinal)).SelectMany(x => Nums(x.MoTa)).ToHashSet();
        var items = new List<(string Ten, string? Date)>();
        foreach (var c in cands)
        {
            if (c.Facts.Count == 0 || items.Any(x => x.Ten == c.Ten)) continue;
            // Dòng có tên và các dòng con ngay sau (gạch đầu dòng thụt vào), tối đa 6 dòng
            var idx = new List<int>();
            for (var i = 0; i < lines.Length; i++)
            {
                if (!c.Keys.Any(k => TextUtil.HasPhrase(normLines[i], k))) continue;
                idx.Add(i);
                for (var j = i + 1; j < lines.Length && j <= i + 6; j++)
                {
                    if (j > i + 1 && (lines[j].Trim().Length == 0 || !char.IsWhiteSpace(lines[j][0]))) break;
                    idx.Add(j);
                }
            }
            var quoted = idx.Where(i => lineNums[i].Overlaps(c.Facts)).ToList();
            if (quoted.Count == 0)
            {
                // Mô hình gọi bằng tên khác (tiếng Việt): nhận ra qua số điện thoại hoặc số tiền riêng của mục
                var strong = c.Facts.Where(t => !t.Contains(':') && t.Length >= 5 && moneyCount.GetValueOrDefault(t) == 1 && !descNums.Contains(t)).ToHashSet();
                idx = Enumerable.Range(0, lines.Length).Where(i => linePhones[i].Overlaps(c.Strong) || lineNums[i].Overlaps(strong)).ToList();
                if (idx.Count == 0) continue;
            }
            quotedNames?.Add(c.Ten);
            var near = string.Join("\n", idx.Distinct().Select(i => lines[i]));
            if (c.Date is null ? near.Contains("không ghi ngày", StringComparison.OrdinalIgnoreCase)
                               : Regex.Match(c.Date, @"\d{4}") is { Success: true } y && near.Contains(y.Value)) continue;   // đã ghi đúng
            items.Add((c.Ten, c.Date));
        }
        if (items.Count == 0) return [];
        var dated = items.Where(x => x.Date is not null).Take(8).Select(x => $"{x.Ten} {ShowDate(x.Date!)}").ToList();
        var undated = items.Where(x => x.Date is null).Take(8).Select(x => x.Ten).ToList();
        var text = dated.Count > 0
            ? "Ngày cập nhật trên Wikivoyage của giá, giờ, điện thoại vừa nêu: " + string.Join("; ", dated) + "." +
              (undated.Count > 0 ? " Không ghi ngày cập nhật: " + string.Join("; ", undated) + "." : "")
            : "Wikivoyage không ghi ngày cập nhật cho giá, giờ, điện thoại vừa nêu của: " + string.Join("; ", undated) + ".";
        return [text + " Thông tin có thể đã thay đổi, hãy kiểm tra lại trước khi đi."];
    }

    // "Khu tâm linh Tam Chúc" → thêm "tam chuc"; "Thị trấn Hoàng Hôn (Sunset Town)" → "thi tran hoang hon", "sunset town";
    // "Khu di tích Kim Liên" → thêm "kim lien"; "Hồ Ba Bể" → "ba be"; "Bãi biển Cửa Lò" → "cua lo" (khóa dưới 4 ký tự bị bỏ)
    private static readonly string[] PlacePrefixes = { "khu tam linh ", "vuon quoc gia ", "thang canh ", "bai tam ", "khu du lich ",
        "khu di tich ", "di tich ", "bai bien ", "ho ", "nui ", "dong ", "doi che ", "dinh " };
    internal static IEnumerable<string> PlaceKeys(string ten)
    {
        var keys = new List<string>();
        var m = Regex.Match(ten, @"^(.*?)\s*\((.*)\)\s*$");
        keys.Add(TextUtil.Normalize(m.Success ? m.Groups[1].Value : ten).Trim());
        if (m.Success) keys.AddRange(m.Groups[2].Value.Split(',').Select(p => TextUtil.Normalize(p).Trim()));
        foreach (var p in PlacePrefixes)
            if (keys[0].StartsWith(p)) keys.Add(keys[0][p.Length..]);
        return keys.Where(k => k.Length >= 4);
    }

    // "Cánh đồng Chum (Phonsavan)" → "canh dong chum", "phonsavan"; "Vườn quốc gia Cát Tiên" → thêm "cat tien"
    private static IEnumerable<string> Keys(DiemDen d)
    {
        var ten = d.Ten;
        var keys = new List<string>();
        var m = Regex.Match(ten, @"^(.*?)\s*\((.*)\)\s*$");
        var main = m.Success ? m.Groups[1].Value : ten;
        keys.Add(TextUtil.Normalize(main).Trim());
        // Phần trong ngoặc là tên khác ("London", "Phonsavan"), trừ khi đó là tên quốc gia ("Viên (Áo)", "Kep (Campuchia)")
        if (m.Success && TextUtil.Normalize(m.Groups[2].Value).Trim() != TextUtil.Normalize(d.QuocGia).Trim())
            keys.Add(TextUtil.Normalize(m.Groups[2].Value).Trim());
        var k0 = keys[0];
        if (k0.StartsWith("vuon quoc gia ")) keys.Add(k0["vuon quoc gia ".Length..]);
        return keys.Where(k => k.Length > 0);
    }
}
