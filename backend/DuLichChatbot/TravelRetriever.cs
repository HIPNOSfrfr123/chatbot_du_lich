using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Truy xuất dữ liệu du lịch cho một câu hỏi và dựng khối "DỮ LIỆU DU LỊCH" đưa vào prompt.
/// Các bước: chuẩn hóa câu hỏi → nhận diện điểm đến (tên, tên gọi khác, quốc gia), tháng, số ngày, ý định
/// → truy vấn dữ liệu có cấu trúc → xếp lịch trình theo số ngày (ItineraryBuilder) → RAG trên mô tả.
/// LLM chỉ diễn đạt lại dữ liệu này. Đây là hàm thuần nên dễ kiểm thử.
/// </summary>
public static class TravelRetriever
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly Dictionary<string, string> Countries = new()
    {
        ["thai lan"] = "Thái Lan", ["thailand"] = "Thái Lan", ["nhat ban"] = "Nhật Bản", ["japan"] = "Nhật Bản",
        ["han quoc"] = "Hàn Quốc", ["korea"] = "Hàn Quốc", ["campuchia"] = "Campuchia", ["cambodia"] = "Campuchia",
        ["malaysia"] = "Malaysia", ["indonesia"] = "Indonesia", ["dai loan"] = "Đài Loan (Trung Quốc)", ["taiwan"] = "Đài Loan (Trung Quốc)",
        ["viet nam"] = "Việt Nam", ["laos"] = "Lào", ["france"] = "Pháp",
        ["trung quoc"] = "Trung Quốc", ["china"] = "Trung Quốc", ["australia"] = "Úc",
        ["myanmar"] = "Myanmar", ["mien dien"] = "Myanmar", ["philippines"] = "Philippines", ["philippin"] = "Philippines", ["phi lip pin"] = "Philippines",
        ["phi luat tan"] = "Philippines", ["brunei"] = "Brunei", ["india"] = "Ấn Độ", ["nepal"] = "Nepal", ["sri lanka"] = "Sri Lanka",
        ["uae"] = "Các Tiểu vương quốc Ả Rập Thống nhất (UAE)", ["a rap thong nhat"] = "Các Tiểu vương quốc Ả Rập Thống nhất (UAE)",
        ["tho nhi ky"] = "Thổ Nhĩ Kỳ", ["turkey"] = "Thổ Nhĩ Kỳ", ["vuong quoc anh"] = "Vương quốc Anh", ["england"] = "Vương quốc Anh",
        ["italy"] = "Ý", ["italia"] = "Ý", ["tay ban nha"] = "Tây Ban Nha", ["spain"] = "Tây Ban Nha", ["ha lan"] = "Hà Lan",
        ["netherlands"] = "Hà Lan", ["germany"] = "Đức", ["cong hoa sec"] = "Séc", ["czech"] = "Séc", ["austria"] = "Áo",
        ["hungary"] = "Hungary", ["thuy si"] = "Thụy Sĩ", ["switzerland"] = "Thụy Sĩ", ["hy lap"] = "Hy Lạp", ["greece"] = "Hy Lạp",
        ["bo dao nha"] = "Bồ Đào Nha", ["portugal"] = "Bồ Đào Nha", ["russia"] = "Nga", ["lien bang nga"] = "Nga",
        ["iceland"] = "Iceland", ["hoa ky"] = "Mỹ", ["usa"] = "Mỹ", ["canada"] = "Canada", ["mexico"] = "Mexico", ["me hi co"] = "Mexico",
        ["brazil"] = "Brazil", ["braxin"] = "Brazil", ["new zealand"] = "New Zealand", ["niu di lan"] = "New Zealand",
        ["ai cap"] = "Ai Cập", ["egypt"] = "Ai Cập", ["maroc"] = "Maroc", ["morocco"] = "Maroc", ["nam phi"] = "Nam Phi", ["south africa"] = "Nam Phi",
    };

    // "Lào" và "Pháp" sau khi bỏ dấu dễ trùng từ khác ("Lào Cai", "cù lao", "phương pháp", "hợp pháp")
    // nên nhận diện bằng biểu thức riêng thay vì khớp cụm từ.
    private static readonly (Regex Rx, string Country)[] CountryPatterns =
    {
        (new Regex(@"(?<!\bcu )\blao\b(?! (?:cai|dong|xao|luc|chai)\b)", RegexOptions.Compiled), "Lào"),
        (new Regex(@"\b(?:nuoc|di|sang|o|ben|tai|toi|den|du lich|tour) phap\b(?! luat| ly| lenh)", RegexOptions.Compiled), "Pháp"),
        (new Regex(@"\b(?:nuoc|di|sang|o|ben|tai|toi|den|du lich|tour|du hoc) uc\b", RegexOptions.Compiled), "Úc"),
        // Tên nước ngắn dễ trùng từ thường ("ăn đồ", "Mỹ Tho", "áo", "Đức", "Nga", "anh", "ý"): chỉ nhận khi đi kèm từ chỉ việc đi lại
        (new Regex(@"\b(?:nuoc|di|sang|ben|du lich|tour|du hoc) an do\b|^ an do (?:co|nen|thi|mua|thang)\b", RegexOptions.Compiled), "Ấn Độ"),
        (new Regex(@"\b(?:nuoc|sang|ben|du lich|tour|du hoc) my\b|\bdi my(?= (?:choi|du lich|nen|thi|co|mua|thang|vao|khoang|\d+)\b| ?$)", RegexOptions.Compiled), "Mỹ"),
        (new Regex(@"\b(?:nuoc|sang|du lich|tour|du hoc) duc\b(?! (?:ngu|van|tieu|tho|khoac|dai|em|chi|oi))", RegexOptions.Compiled), "Đức"),
        (new Regex(@"\b(?:nuoc|sang|du lich|tour|du hoc) nga\b(?! (?:ngu|van|tieu|tho|khoac|dai|em|chi|oi))", RegexOptions.Compiled), "Nga"),
        (new Regex(@"\b(?:nuoc|sang|du lich|tour|du hoc) anh\b(?! (?:ngu|van|tieu|tho|khoac|dai|em|chi|oi))", RegexOptions.Compiled), "Vương quốc Anh"),
        (new Regex(@"\b(?:nuoc|sang|du lich|tour|du hoc) y\b(?! (?:ngu|van|tieu|tho|khoac|dai|em|chi|oi))", RegexOptions.Compiled), "Ý"),
        (new Regex(@"\b(?:nuoc|sang|du lich|tour|du hoc) ao\b(?! (?:ngu|van|tieu|tho|khoac|dai|em|chi|oi))", RegexOptions.Compiled), "Áo"),
    };

    private static readonly Dictionary<string, string[]> Intents = new()
    {
        ["lich_trinh"] = new[] { "lich trinh", "ke hoach", "plan", "tour", "len lich", "xep lich", "goi y lich", "di may ngay", "nen di may ngay", "may ngay" },
        ["an_uong"] = new[] { "an gi", "mon", "dac san", "am thuc", "quan an", "an uong", "do an", "mon ngon", "qua gi", "mua qua" },
        ["luu_tru"] = new[] { "nen o dau", "o khu nao", "o cho nao", "o dau tien", "khach san", "homestay", "resort", "luu tru", "nghi o", "cho o", "nha nghi", "hostel", "villa", "ngu o" },
        ["thoi_diem"] = new[] { "thang", "mua nao", "mua dep", "khi nao", "luc nao", "thoi diem", "thoi tiet", "tet" },
        ["tham_quan"] = new[] { "choi gi", "tham quan", "dia diem", "di dau", "check in", "co gi", "canh dep", "diem den", "o dau dep" },
        ["chi_phi"] = new[] { "gia ve", "gia phong", "gia ca", "het bao nhieu", "bao nhieu tien", "chi phi", "tien", "re", "dat do", "dat khong", "tiet kiem", "ngan sach", "ve vao" },
        ["di_chuyen"] = new[] { "di chuyen", "di bang gi", "may bay", "xe khach", "tau hoa", "san bay", "den bang" },
    };

    private static readonly Dictionary<string, string[]> Tags = new()
    {
        ["bien"] = new[] { "di bien", "tam bien", "bai bien", "bien dep", "thich bien", "ve bien", "lan bien", "bien dao", "dao", "nghi duong bien" },
        ["nui"] = new[] { "nui", "leo nui", "san may", "mat me", "vung cao", "deo" },
        ["thanh_pho"] = new[] { "thanh pho", "do thi" },
        ["van_hoa"] = new[] { "van hoa", "lich su", "di tich", "co kinh" },
        ["mua_sam"] = new[] { "mua sam", "shopping" },
        ["am_thuc"] = new[] { "an uong", "am thuc" },
    };

    private static readonly Dictionary<string, int> MonthWords = new()
    {
        ["gieng"] = 1, ["mot"] = 1, ["hai"] = 2, ["ba"] = 3, ["tu"] = 4, ["bon"] = 4, ["nam"] = 5, ["sau"] = 6, ["bay"] = 7,
        ["tam"] = 8, ["chin"] = 9, ["muoi"] = 10, ["muoi mot"] = 11, ["muoi hai"] = 12, ["chap"] = 12,
    };

    private static readonly Regex MonthNum = new(@" thang (\d{1,2}) ", RegexOptions.Compiled);
    private static readonly Regex MonthWord = new(@" thang (muoi hai|muoi mot|gieng|chap|mot|hai|ba|tu|bon|nam|sau|bay|tam|chin|muoi) ", RegexOptions.Compiled);
    private static readonly Regex DaysRx = new(@" (\d{1,2}) ?(?:ngay|n ?\d{1,2} ?d) ", RegexOptions.Compiled);

    public static string Vnd(int level) => level switch { 1 => "tiết kiệm", 2 => "trung bình", _ => "cao" };

    // ---------- Nhận diện ----------
    public record Detected(List<DiemDen> Destinations, List<string> CountriesFound, List<int> Months, int? Days,
        HashSet<string> Intents, HashSet<string> Tags, string? Scope, bool FromPrevious);

    // Cụm từ thường gặp chứa tên một điểm đến nhưng không nói về điểm đến đó
    private static readonly string[] NotDestinations =
    {
        "thai binh duong", "cong vien hoa binh", "cong vien tuong niem hoa binh", "bao tang hoa binh", "bao tang tuong niem hoa binh", "vi hoa binh", "hoa binh the gioi",
        "mien tay bac", "mien tay nghe an", "mien tay nuoc my", "mua ha nam nay", "mua ha nam sau", "mua ha nam toi",
    };

    // Tên trùng từ thường khi gõ không dấu ("cua viet nam", "cho ra lich trinh", "gio to"): phải viết đúng dấu mới nhận
    private static readonly HashSet<string> NeedAccents = new()
    {
        "cua viet", "cua tung", "la vang", "cho ra", "nga bay", "gio to", "dat to", "tu le", "mau son", "thanh nam", "so kien", "que bac",
    };

    /// <summary>So khớp tên gọi với câu hỏi. Tên ghi đúng dấu trong CSDL (có chữ hoa) phải khớp cả dấu với từng từ của câu;
    /// từ gõ không dấu vẫn được nhận ("di nghe an"). Tên ghi chữ thường không dấu (tên nước ngoài, viết tắt) chỉ so phần chữ.</summary>
    public static List<DiemDen> DetectDestinations(TravelSnapshot s, string question, List<string> countries)
    {
        var norm = TextUtil.Normalize(question);
        var surface = TextUtil.SurfaceTokens(question);
        var found = new List<(int Pos, int Len, DiemDen D)>();
        var phrases = s.TenGois.Select(t => (Name: t.CachGoi, t.DiemDenId))
            .Concat(s.DiemDens.Select(d => (Name: d.Ten, DiemDenId: d.Id)))
            .Concat(NotDestinations.Select(p => (Name: p, DiemDenId: 0)))
            .Select(p => (Phrase: TextUtil.Normalize(p.Name).Trim(), p.Name, p.DiemDenId))
            .Where(p => p.Phrase.Length > 0)
            .GroupBy(p => p.Phrase)
            .Select(g => (Phrase: g.Key, g.First().DiemDenId,
                Forms: g.Where(p => p.Name.Any(char.IsUpper)).Select(p => TextUtil.SurfaceTokens(p.Name)).ToList()))
            .OrderByDescending(p => p.Phrase.Length);
        var taken = new bool[norm.Length];
        foreach (var (phrase, id, forms) in phrases)
        {
            if (Countries.TryGetValue(phrase, out var c)) { if (TextUtil.HasPhrase(norm, phrase) && !countries.Contains(c)) countries.Add(c); continue; }
            for (var idx = norm.IndexOf(" " + phrase + " ", StringComparison.Ordinal); idx >= 0;
                 idx = norm.IndexOf(" " + phrase + " ", idx + 1, StringComparison.Ordinal))
            {
                if (taken[idx + 1] || !AccentsMatch(norm, idx, phrase, forms, surface)) continue;
                for (var i = idx + 1; i < idx + 1 + phrase.Length; i++) taken[i] = true;
                if (id != 0 && found.All(f => f.D.Id != id)) found.Add((idx, phrase.Length, s.DiemDens.First(x => x.Id == id)));
            }
        }
        foreach (var (key, c) in Countries)
            if (TextUtil.HasPhrase(norm, key) && !countries.Contains(c)) countries.Add(c);
        foreach (var (rx, c) in CountryPatterns)
            if (rx.IsMatch(norm) && !countries.Contains(c)) countries.Add(c);
        return found.OrderBy(f => f.Pos).Select(f => f.D).ToList();
    }

    public static bool RequiresAccents(string phrase) => NeedAccents.Contains(phrase);

    private static bool AccentsMatch(string norm, int idx, string phrase, List<string[]> forms, string[] surface)
    {
        if (forms.Count == 0) return true;
        var first = norm.AsSpan(0, idx + 1).Count(' ') - 1; // thứ tự của từ đầu tiên trong cụm
        var n = phrase.AsSpan().Count(' ') + 1;
        if (first + n > surface.Length) return true;
        var strict = NeedAccents.Contains(phrase);
        return forms.Any(f => f.Length != n || Enumerable.Range(0, n).All(i =>
            TextUtil.SameAccents(surface[first + i], f[i]) || !strict && TextUtil.IsBare(surface[first + i])));
    }

    public static List<int> DetectMonths(string norm, DateTime now)
    {
        var months = new List<int>();
        foreach (Match m in MonthNum.Matches(norm))
            if (int.TryParse(m.Groups[1].Value, out var v) && v is >= 1 and <= 12 && !months.Contains(v)) months.Add(v);
        foreach (Match m in MonthWord.Matches(norm))
            if (MonthWords.TryGetValue(m.Groups[1].Value, out var v) && !months.Contains(v)) months.Add(v);
        void Add(params int[] ms) { foreach (var x in ms) if (!months.Contains(x)) months.Add(x); }
        if (TextUtil.HasPhrase(norm, "mua he")) Add(6, 7, 8);
        if (TextUtil.HasPhrase(norm, "mua thu")) Add(9, 10, 11);
        if (TextUtil.HasPhrase(norm, "mua dong")) Add(12, 1, 2);
        if (TextUtil.HasPhrase(norm, "mua xuan")) Add(2, 3, 4);
        if (TextUtil.HasPhrase(norm, "tet")) Add(1, 2);
        if (TextUtil.HasPhrase(norm, "thang nay")) Add(now.Month);
        if (TextUtil.HasPhrase(norm, "thang sau") || TextUtil.HasPhrase(norm, "thang toi")) Add(now.Month % 12 + 1);
        return months;
    }

    public static int? DetectDays(string norm)
    {
        var m = DaysRx.Match(norm);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var d)) return Math.Clamp(d, 1, 7);
        if (TextUtil.HasPhrase(norm, "cuoi tuan")) return 2;
        return null;
    }

    public static Detected Detect(TravelSnapshot s, string question, IReadOnlyList<string> previous, DateTime now)
    {
        var norm = TextUtil.Normalize(question);
        var countries = new List<string>();
        var dest = DetectDestinations(s, question, countries);
        var intents = Intents.Where(kv => kv.Value.Any(p => TextUtil.HasPhrase(norm, p))).Select(kv => kv.Key).ToHashSet();
        var tags = Tags.Where(kv => kv.Value.Any(p => TextUtil.HasPhrase(norm, p))).Select(kv => kv.Key).ToHashSet();
        string? scope = TextUtil.HasPhrase(norm, "nuoc ngoai") || TextUtil.HasPhrase(norm, "quoc te") ? "nuoc_ngoai"
            : TextUtil.HasPhrase(norm, "trong nuoc") || TextUtil.HasPhrase(norm, "viet nam") ? "trong_nuoc" : null;
        var months = DetectMonths(norm, now);
        var days = DetectDays(norm);
        if (days is not null) intents.Add("lich_trinh");
        var fromPrevious = false;

        // Câu nối tiếp ("còn ăn gì?", "4 ngày thì sao?"): lấy điểm đến từ câu hỏi trước
        if (dest.Count == 0 && countries.Count == 0 && tags.Count == 0 && months.Count == 0 || dest.Count == 0 && countries.Count == 0 && intents.Count > 0 && months.Count == 0)
        {
            foreach (var prev in previous)
            {
                var pn = TextUtil.Normalize(prev);
                var pc = new List<string>();
                var pd = DetectDestinations(s, prev, pc);
                if (pd.Count == 0) continue;
                dest = pd; fromPrevious = true;
                if (days is null && intents.Contains("lich_trinh")) days = DetectDays(pn);
                break;
            }
        }
        return new Detected(dest, countries, months, days, intents, tags, scope, fromPrevious);
    }

    // ---------- Dựng khối dữ liệu ----------
    private static readonly object IndexLock = new();
    private static TravelSnapshot? _indexed;
    private static RagIndex? _rag;

    // "Nhận phòng ?, trả phòng noon" → "trả phòng 12:00" (139 mục Wikivoyage thiếu một trong hai giờ)
    private static string CleanHours(string g) => System.Text.RegularExpressions.Regex.Replace(
        System.Text.RegularExpressions.Regex.Replace(g, @"Nhận phòng \?,\s*|,?\s*trả phòng \?", ""), @"\bnoon\b", "12:00",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();

    /// <summary>Chỉ 4 đoạn tài liệu BM25 trên toàn kho, không nhận diện điểm đến (phương án "RAG đơn thuần" để so sánh trong báo cáo).</summary>
    public static string Bm25Only(TravelSnapshot s, string question) => "## ĐOẠN TÀI LIỆU LIÊN QUAN\n" +
        string.Join("\n", GetRag(s).Search(TextUtil.Normalize(question), Array.Empty<int>(), 4).Select(h => $"[{h.Doc.TieuDe}] {h.Doc.NoiDung}"));

    private static RagIndex GetRag(TravelSnapshot s)
    {
        lock (IndexLock)
        {
            if (!ReferenceEquals(_indexed, s) || _rag is null) { _rag = new RagIndex(s.TaiLieus); _indexed = s; }
            return _rag;
        }
    }

    public static string Build(TravelSnapshot s, string question, IReadOnlyList<string> previousUserMessages, DateTime now)
        => Build(s, question, previousUserMessages, now, out _);

    /// <param name="usedDestinationIds">Điểm đến có nội dung (mô tả, địa điểm, tài liệu RAG) trong ngữ cảnh: chỉ những điểm này mới được ghi nguồn.</param>
    public static string Build(TravelSnapshot s, string question, IReadOnlyList<string> previousUserMessages, DateTime now,
        out IReadOnlyList<int> usedDestinationIds)
    {
        var det = Detect(s, question, previousUserMessages, now);
        var sb = new StringBuilder();
        sb.AppendLine($"Hôm nay: {now.ToString("dd/MM/yyyy", Inv)}.");
        sb.AppendLine("Nhận diện từ câu hỏi: điểm đến = " + (det.Destinations.Count == 0
                ? (det.CountriesFound.Count > 0 ? "chưa chọn điểm cụ thể (khách hỏi theo quốc gia: giới thiệu các điểm đến của quốc gia đó bên dưới)" : "chưa rõ")
                : string.Join(", ", det.Destinations.Select(d => d.Ten)))
                      + (det.FromPrevious ? " (hiểu theo câu hỏi trước của khách)" : "")
                      + (det.CountriesFound.Count > 0 ? "; quốc gia = " + string.Join(", ", det.CountriesFound) : "")
                      + (det.Months.Count > 0 ? "; tháng = " + string.Join(", ", det.Months) : "")
                      + (det.Days is not null ? $"; số ngày = {det.Days}" : "")
                      + (det.Intents.Count > 0 ? "; ý định = " + string.Join(", ", det.Intents) : "")
                      + (det.Tags.Count > 0 ? "; sở thích = " + string.Join(", ", det.Tags) : "") + ".");
        sb.AppendLine();

        var dests = det.Destinations.Take(3).ToList();
        if (dests.Count == 0 && det.CountriesFound.Count > 0)
            dests = s.DiemDens.Where(d => det.CountriesFound.Contains(d.QuocGia) && d.QuocGia != "Việt Nam").ToList();

        // Quốc gia có nhiều điểm đến: chỉ trình bày chi tiết 8 điểm đầu, các điểm còn lại chỉ nêu tên để ngữ cảnh không quá dài
        var extraNames = new List<string>();
        if (dests.Count > 8 && det.Destinations.Count == 0)
        {
            extraNames = dests.Skip(8).Select(d => d.Ten).ToList();
            dests = dests.Take(8).ToList();
        }

        var recommended = new List<int>();
        var season = AppendSeason(sb, s, question, det, dests);
        if (dests.Count == 0)
            recommended = season.Count > 0 ? season : AppendRecommendations(sb, s, det);
        else
            foreach (var d in dests)
            {
                AppendDestination(sb, s, d, det, compact: dests.Count > 1);
                if (dests.Count <= 2) AppendCoSo(sb, s, d, det, TextUtil.Normalize(question));
            }
        if (extraNames.Count > 0)
            sb.AppendLine($"## CÁC ĐIỂM ĐẾN KHÁC CÙNG QUỐC GIA (chưa nêu chi tiết, khách có thể hỏi riêng)\n- {string.Join(", ", extraNames)}\n");

        // RAG: đoạn mô tả, kinh nghiệm liên quan
        var ids = dests.Count > 0 ? dests.Select(d => d.Id).ToList() : recommended;
        usedDestinationIds = ids;
        var hits = dests.Count == 0 && recommended.Count == 0
            ? new List<(TaiLieu Doc, double Score)>()
            : GetRag(s).Search(TextUtil.Normalize(question), ids, k: dests.Count > 0 ? 4 : 3);
        sb.AppendLine("## ĐOẠN TÀI LIỆU LIÊN QUAN (truy xuất RAG, nguyên văn)");
        if (hits.Count == 0) sb.AppendLine("- Không có đoạn tài liệu đủ liên quan.");
        foreach (var (doc, score) in hits) sb.AppendLine($"- [{doc.TieuDe}] (độ liên quan {score:0.0}): {doc.NoiDung}");
        sb.AppendLine();

        sb.AppendLine("## DANH SÁCH ĐIỂM ĐẾN CÓ TRONG DỮ LIỆU (chỉ để biết phạm vi)");
        sb.AppendLine("- Trong nước: " + string.Join(", ", s.DiemDens.Where(d => d.PhamVi == "trong_nuoc").Select(d => d.Ten)));
        // Gom theo quốc gia cho ngắn gọn (200 điểm đến)
        sb.AppendLine("- Nước ngoài: " + string.Join("; ", s.DiemDens.Where(d => d.PhamVi == "nuoc_ngoai")
            .GroupBy(d => d.QuocGia).Select(g => $"{g.Key}: {string.Join(", ", g.Select(d => d.Ten))}")));
        sb.AppendLine("- Phần nhóm tự biên soạn KHÔNG có giá vé, giá phòng, giờ mở cửa; chi phí chỉ có mức tương đối (tiết kiệm, trung bình, cao). "
            + "Giá, giờ mở cửa, điện thoại chỉ có trong mục CƠ SỞ THAM KHẢO và phần [ ] của địa điểm lấy từ Wikivoyage (dữ liệu cũ, ghi năm cập nhật); không tự ước tính con số nào khác.");
        return sb.ToString().TrimEnd();
    }

    private static string MonthText(TravelSnapshot s, int destId, int m)
    {
        var t = s.Thangs.FirstOrDefault(x => x.DiemDenId == destId && x.Thang == m);
        if (t is null) return $"tháng {m}: không có dữ liệu";
        var level = t.MucDo switch { 3 => "rất nên đi", 2 => "đi được", _ => "không khuyến khích" };
        return $"tháng {m}: {level}" + (string.IsNullOrWhiteSpace(t.GhiChu) ? "" : $" ({t.GhiChu})");
    }

    private static void AppendDestination(StringBuilder sb, TravelSnapshot s, DiemDen d, Detected det, bool compact)
    {
        var all = det.Intents.Count == 0;   // câu hỏi chung về điểm đến: đưa đủ các mục chính
        sb.AppendLine($"## ĐIỂM ĐẾN: {d.Ten} ({d.QuocGia}, {d.Vung})");
        sb.AppendLine($"- Mô tả: {d.MoTa}");
        sb.AppendLine($"- Khí hậu: {d.KhiHau}");
        sb.AppendLine($"- Số ngày gợi ý: {d.NgayTu} đến {d.NgayDen} ngày. Mức chi phí tương đối: {Vnd(d.ChiPhi)}.");
        if (all || det.Intents.Contains("di_chuyen") || det.Intents.Contains("lich_trinh"))
            sb.AppendLine($"- Di chuyển: {d.DiChuyen}");
        if (!string.IsNullOrWhiteSpace(d.LuuY)) sb.AppendLine($"- Lưu ý: {d.LuuY}");
        if (!string.IsNullOrWhiteSpace(d.NguonUrl))
            sb.AppendLine(d.NguonId is 3 or 5
                ? $"- Nguồn dữ liệu: tổng quan do nhóm biên soạn; địa điểm tham quan lấy từ Wikivoyage ({(d.NguonId == 5 ? "bản xuất năm 2016" : "bản tháng 12/2026")}, giấy phép {d.GiayPhep}, {d.NguonUrl}), mô tả do nhóm phỏng dịch sang tiếng Việt, phần [ ] giữ theo bản gốc."
                : $"- Nguồn dữ liệu: Wikivoyage, các cộng tác viên Wikivoyage, giấy phép {d.GiayPhep ?? "CC BY-SA"} ({d.NguonUrl}); nội dung đã phỏng dịch.");

        var best = s.Thangs.Where(t => t.DiemDenId == d.Id && t.MucDo == 3).Select(t => t.Thang).ToList();
        var avoid = s.Thangs.Where(t => t.DiemDenId == d.Id && t.MucDo == 1).Select(t => t.Thang).ToList();
        sb.AppendLine($"- Tháng rất nên đi: {string.Join(", ", best)}" + (avoid.Count > 0 ? $"; tháng không khuyến khích: {string.Join(", ", avoid)}" : ""));
        foreach (var m in det.Months) sb.AppendLine($"- Đánh giá {MonthText(s, d.Id, m)}");
        // Lần chạy v1.8.3: hỏi "khi nào đi Hà Giang đẹp nhất" mà ngữ cảnh chỉ có số tháng, thiếu lý do (hoa tam giác mạch, hoa đào, hoa mận)
        var notes = s.Thangs.Where(t => t.DiemDenId == d.Id && !string.IsNullOrWhiteSpace(t.GhiChu) && (!compact || t.MucDo == 3))
            .OrderBy(t => t.Thang).GroupBy(t => t.GhiChu!).Select(g => $"tháng {string.Join(", ", g.Select(t => t.Thang))}: {g.Key}").ToList();
        if (notes.Count > 0) sb.AppendLine("- Ghi chú theo tháng: " + string.Join("; ", notes) + ".");

        var places = s.DiaDiems.Where(x => x.DiemDenId == d.Id).OrderBy(x => x.UuTien).ToList();
        var wantPlaces = all || det.Intents.Contains("tham_quan") || det.Intents.Contains("lich_trinh");
        var shownPlaces = wantPlaces ? places : places.Where(x => x.UuTien == 1).ToList();
        if (compact) shownPlaces = shownPlaces.Where(x => x.UuTien == 1).ToList();
        sb.AppendLine("### Địa điểm tham quan" + (wantPlaces && !compact ? "" : " (chỉ các điểm nổi bật)"));
        foreach (var x in shownPlaces)
            sb.AppendLine($"- {x.Ten} [{LoaiText(x.Loai)}; khu vực {x.KhuVuc}; {(x.Gio > 12 ? "tour nhiều ngày" : $"khoảng {x.Gio.ToString("0.#", Inv)} giờ")}; {BuoiText(x.Buoi)}; ưu tiên {x.UuTien}"
                          + (x.NgoaiThanh ? "; xa trung tâm" : "") + $"]: {x.MoTa}" + (x.LuuY is null ? "" : $" Lưu ý: {x.LuuY}"));

        if (all || det.Intents.Contains("an_uong") || det.Intents.Contains("lich_trinh"))
        {
            sb.AppendLine("### Ẩm thực");
            foreach (var m in s.MonAns.Where(x => x.DiemDenId == d.Id))
                sb.AppendLine($"- {m.Ten} [{MonText(m.Loai)}]: {m.MoTa}" + (m.NoiAn is null ? "" : $" Nơi ăn gợi ý: {m.NoiAn}."));
        }
        else if (det.Intents.Contains("tham_quan") && !compact)
        {
            // Hỏi "có gì chơi": prompt yêu cầu gợi ý cả món ăn, nơi ở nên đưa bản tóm tắt, tránh mô hình nói nhầm là dữ liệu không có
            sb.AppendLine("### Món nên thử và nơi ở (tóm tắt)");
            sb.AppendLine("- Món nên thử: " + string.Join("; ", s.MonAns.Where(x => x.DiemDenId == d.Id).Take(5).Select(x => x.Ten)) + ".");
            if (!det.Intents.Contains("luu_tru") && !det.Intents.Contains("chi_phi"))
                sb.AppendLine("- Khu vực nên ở: " + string.Join("; ", s.LuuTrus.Where(x => x.DiemDenId == d.Id).Select(o => $"{o.KhuVuc} ({o.LoaiHinh}, mức giá tương đối {Vnd(o.MucGia)})")) + ".");
        }
        if (all || det.Intents.Contains("luu_tru") || det.Intents.Contains("lich_trinh") || det.Intents.Contains("chi_phi"))
        {
            sb.AppendLine("### Khu vực lưu trú (không có tên khách sạn, giá phòng cụ thể)");
            foreach (var o in s.LuuTrus.Where(x => x.DiemDenId == d.Id))
                sb.AppendLine($"- {o.KhuVuc}: {o.LoaiHinh}; hợp {o.PhuHop}; mức giá tương đối {Vnd(o.MucGia)}. {o.MoTa}");
        }
        if (det.Intents.Contains("lich_trinh") && !compact)
        {
            var days = det.Days ?? d.NgayTu;
            sb.AppendLine($"### LỊCH TRÌNH GỢI Ý {days} NGÀY (hệ thống xếp từ CSDL theo ưu tiên, khu vực và thời lượng)");
            if (days < d.NgayTu) sb.AppendLine($"- Lưu ý: số ngày khách chọn ít hơn mức gợi ý tối thiểu ({d.NgayTu} ngày), lịch trình sẽ khá dày.");
            foreach (var line in ItineraryBuilder.Build(places, days)) sb.AppendLine(line);
        }
        sb.AppendLine();
    }

    // Từ khóa tiếng Việt -> loại cơ sở và từ tiếng Anh để xếp hạng mô tả Wikivoyage
    private static readonly (string[] Vi, string Loai, string[] En)[] CoSoKeywords =
    {
        (new[] { "lan bien", "di lan", "hoc lan", "lan ngam", "snorkel", "dive", "diving", "scuba" }, "hoat_dong", new[] { "dive", "diving", "scuba", "snorkel", "padi", "reef" }),
        (new[] { "spa", "massage", "mat xa", "xong hoi" }, "hoat_dong", new[] { "spa", "massage", "sauna", "onsen" }),
        (new[] { "tour", "thue xe", "thue thuyen", "kayak", "leo nui", "trekking", "trek", "zipline", "hoc nau an", "lop nau an" }, "hoat_dong", new[] { "tour", "rent", "rental", "kayak", "trek", "hike", "cooking", "class", "boat", "bike" }),
        (new[] { "quan bar", "bar", "pub", "club", "bia", "ruou", "song ve dem", "cuoc song ve dem" }, "do_uong", new[] { "bar", "pub", "beer", "cocktail", "club", "wine" }),
        (new[] { "ca phe", "cafe", "coffee", "tra sua" }, "do_uong", new[] { "cafe", "coffee", "tea" }),
        (new[] { "di cho", "cho dem", "cho truyen thong", "mua sam", "mua qua", "trung tam thuong mai", "mall", "dac san" }, "mua_sam", new[] { "market", "mall", "shop", "souvenir", "bazaar" }),
        (new[] { "khach san", "nha nghi", "hostel", "homestay", "resort", "cho o", "dat phong", "ngu o", "nghi o" }, "luu_tru", new[] { "hotel", "hostel", "guesthouse", "resort", "room", "dorm" }),
        (new[] { "nha hang", "quan an", "an gi", "an o dau", "mon", "an toi", "an sang" }, "an_uong", new[] { "restaurant", "food", "dish", "noodle", "seafood" }),
    };
    private static readonly Dictionary<string, string[]> ViToEn = new()
    {
        ["hai san"] = new[] { "seafood", "fish", "crab", "shrimp" }, ["pho"] = new[] { "pho" }, ["chay"] = new[] { "vegetarian", "vegan" },
        ["re"] = new[] { "cheap", "budget", "inexpensive" }, ["gia re"] = new[] { "cheap", "budget" }, ["sang trong"] = new[] { "luxury", "upscale", "fine" },
        ["cao cap"] = new[] { "luxury", "upscale" }, ["view"] = new[] { "view", "views" }, ["bien"] = new[] { "beach", "sea" },
        ["dia phuong"] = new[] { "local" }, ["nuong"] = new[] { "grill", "bbq", "barbecue" }, ["lau"] = new[] { "hotpot", "hot pot" },
        ["mi"] = new[] { "noodle", "ramen" }, ["sushi"] = new[] { "sushi" }, ["gia dinh"] = new[] { "family" }, ["dem"] = new[] { "night" },
        ["dai noi"] = new[] { "imperial", "citadel" }, ["kinh thanh"] = new[] { "citadel", "imperial" }, ["lang"] = new[] { "tomb", "mausoleum" },
        ["chua"] = new[] { "pagoda", "temple", "wat" }, ["bao tang"] = new[] { "museum" }, ["cung dien"] = new[] { "palace" },
        ["nha tho"] = new[] { "church", "cathedral", "basilica" }, ["thap"] = new[] { "tower" }, ["thac"] = new[] { "waterfall", "falls" },
        ["cong vien"] = new[] { "park" }, ["vuon quoc gia"] = new[] { "national park" }, ["phao dai"] = new[] { "fort", "fortress" },
        ["thanh co"] = new[] { "citadel", "castle", "old town" }, ["lau dai"] = new[] { "castle" }, ["dao"] = new[] { "island" },
    };
    private static readonly string[] AskHours = { "mo cua", "may gio", "gio mo", "dong cua", "gio giac", "gia ve", "ve vao", "ve bao nhieu", "mat phi", "mien phi" };
    private static readonly Dictionary<string, string> CoSoText = new()
    {
        ["an_uong"] = "nhà hàng, quán ăn", ["do_uong"] = "quán bar, cà phê", ["luu_tru"] = "khách sạn, nhà nghỉ", ["mua_sam"] = "mua sắm",
        ["hoat_dong"] = "hoạt động, tour, lặn biển, spa", ["tham_quan"] = "điểm tham quan khác", ["khac"] = "khác",
    };

    /// <summary>Cơ sở tham khảo Wikivoyage (bản 12/2026) theo ý định câu hỏi; giữ nguyên giá, giờ, điện thoại kèm ngày cập nhật.</summary>
    private static void AppendCoSo(StringBuilder sb, TravelSnapshot s, DiemDen d, Detected det, string norm)
    {
        var items = s.CoSos.Where(x => x.DiemDenId == d.Id).ToList();
        if (items.Count == 0) return;
        var want = new Dictionary<string, int>();
        void Want(string loai, int n) => want[loai] = Math.Max(want.GetValueOrDefault(loai), n);
        var en = new List<string>();
        foreach (var (vi, loai, words) in CoSoKeywords)
            if (vi.Any(k => TextUtil.HasPhrase(norm, k))) { Want(loai, 8); en.AddRange(words); }
        foreach (var (vi, words) in ViToEn) if (TextUtil.HasPhrase(norm, vi)) en.AddRange(words);
        if (det.Intents.Contains("an_uong")) { Want("an_uong", 6); Want("do_uong", 2); }
        if (det.Intents.Contains("luu_tru")) Want("luu_tru", 8);
        if (det.Intents.Contains("chi_phi")) { Want("luu_tru", 4); Want("an_uong", 4); }
        if (det.Intents.Contains("tham_quan")) { Want("hoat_dong", 4); Want("tham_quan", 3); }
        if (det.Intents.Contains("lich_trinh")) Want("hoat_dong", 3);
        if (det.Tags.Contains("mua_sam")) Want("mua_sam", 6);
        if (AskHours.Any(k => TextUtil.HasPhrase(norm, k))) Want("tham_quan", 8);
        if (want.Count == 0) { Want("an_uong", 3); Want("luu_tru", 3); Want("hoat_dong", 3); }

        var terms = en.Select(w => w.ToLowerInvariant()).Distinct().ToList();
        double Score(CoSo x)
        {
            var text = (x.Ten + " " + x.MoTa).ToLowerInvariant();
            return terms.Count(t => text.Contains(t)) * 3 + (x.MoTa is null ? 0 : 1) + (x.Gia is null ? 0 : 0.5) + (x.GioMoCua is null ? 0 : 0.3);
        }
        sb.AppendLine($"### CƠ SỞ THAM KHẢO TẠI {d.Ten.ToUpperInvariant()} (Wikivoyage, các cộng tác viên Wikivoyage, CC BY-SA 4.0; mỗi mục có ngày cập nhật riêng ghi đầu ngoặc, giá, giờ, điện thoại có thể đã thay đổi)");
        foreach (var (loai, n) in want)
        {
            var pick = items.Where(x => x.Loai == loai).OrderByDescending(Score).Take(n).ToList();
            if (pick.Count == 0) continue;
            sb.AppendLine($"- Nhóm {CoSoText.GetValueOrDefault(loai, loai)}:");
            foreach (var x in pick)
            {
                // Ngày cập nhật đặt đầu ngoặc để mô hình nêu đúng ngày của từng mục (không gộp thành "bản tháng 12/2026")
                var parts = new List<string> { x.NgayCapNhat is null ? "Wikivoyage không ghi ngày cập nhật" : $"cập nhật trên Wikivoyage: {x.NgayCapNhat}" };
                if (x.KhuVuc is not null) parts.Add($"khu {x.KhuVuc}");
                if (x.DiaChi is not null) parts.Add($"địa chỉ: {x.DiaChi}");
                if (x.GioMoCua is not null && CleanHours(x.GioMoCua) is { Length: > 0 } gio) parts.Add($"giờ: {gio}");
                if (x.Gia is not null) parts.Add($"giá: {x.Gia}");
                if (x.DienThoai is not null) parts.Add($"điện thoại: {x.DienThoai}");
                if (x.Website is not null) parts.Add($"web: {x.Website}");
                var mo = x.MoTa is null ? "" : (x.MoTa.Length > 320 ? x.MoTa[..320] + "..." : x.MoTa);
                sb.AppendLine($"  - {x.Ten} ({string.Join("; ", parts)}): {mo}");
            }
        }
        sb.AppendLine();
    }

    // Khách hỏi món ăn mà chưa chọn điểm đến: kèm món của từng nơi để mô hình không tự nêu món ngoài dữ liệu
    private static string Foods(TravelSnapshot s, DiemDen d, Detected det) => !det.Intents.Contains("an_uong") ? "" :
        " Món nên thử: " + string.Join("; ", s.MonAns.Where(x => x.DiemDenId == d.Id).Take(5).Select(x => x.Ten)) + ".";

    // Cảnh theo mùa khách hay hỏi: tìm trong ghi chú từng tháng thay vì chỉ dựa vào tháng nên đi
    private static readonly (string Label, string[] Ask, string[] Note)[] Seasons =
    {
        ("lá vàng, lá đỏ mùa thu", new[] { "lá vàng", "lá đỏ", "lá phong", "la vang mua thu", "la do mua thu", "la phong" }, new[] { "lá vàng", "lá đỏ", "lá phong", "lá thu" }),
        ("hoa anh đào", new[] { "anh đào", "hoa anh dao" }, new[] { "anh đào" }),
        ("hoa tam giác mạch", new[] { "tam giác mạch", "tam giac mach" }, new[] { "tam giác mạch" }),
        ("hoa dã quỳ", new[] { "dã quỳ", "hoa da quy" }, new[] { "dã quỳ" }),
        ("lúa chín", new[] { "lúa chín", "mùa lúa", "lua chin", "mua lua" }, new[] { "lúa chín" }),
        ("mùa nước nổi", new[] { "nước nổi", "nuoc noi" }, new[] { "nước nổi" }),
    };

    private static List<int> AppendSeason(StringBuilder sb, TravelSnapshot s, string question, Detected det, List<DiemDen> dests)
    {
        var shown = new List<int>();
        var q = " " + string.Join(' ', TextUtil.SurfaceTokens(question)).Normalize(NormalizationForm.FormC) + " ";
        foreach (var (label, ask, note) in Seasons)
        {
            if (!ask.Any(a => q.Contains(" " + a + " ", StringComparison.Ordinal))) continue;
            var rows = s.Thangs.Where(t => t.GhiChu is not null && note.Any(n => t.GhiChu.Contains(n, StringComparison.OrdinalIgnoreCase)))
                .GroupBy(t => t.DiemDenId).Select(g => (D: s.DiemDens.First(d => d.Id == g.Key), Ms: g.OrderBy(t => t.Thang).ToList()))
                .Where(x => (det.Scope is null || x.D.PhamVi == det.Scope) && (dests.Count == 0 || dests.Contains(x.D))).Take(12).ToList();
            sb.AppendLine($"## NƠI CÓ GHI CHÚ VỀ {label.ToUpperInvariant()} TRONG DỮ LIỆU (chỉ những nơi này; không suy ra cho nơi khác)");
            if (rows.Count == 0) sb.AppendLine("- Không có điểm đến nào phù hợp điều kiện đã nêu có ghi chú này.");
            foreach (var (d, ms) in rows)
            {
                shown.Add(d.Id);
                sb.AppendLine($"- {d.Ten} ({d.QuocGia}): {d.MoTa} " + string.Join("; ", ms.Select(t => $"tháng {t.Thang}: {t.GhiChu}")) + ".");
            }
            sb.AppendLine();
        }
        return shown.Distinct().ToList();
    }

    private static List<int> AppendRecommendations(StringBuilder sb, TravelSnapshot s, Detected det)
    {
        var shown = new List<int>();
        var cand = s.DiemDens.AsEnumerable();
        if (det.Scope is not null) cand = cand.Where(d => d.PhamVi == det.Scope);
        if (det.Tags.Count > 0) cand = cand.Where(d => det.Tags.Any(t => d.LoaiHinh.Split(',').Contains(t)));
        var list = cand.ToList();
        if (det.Months.Count > 0)
        {
            sb.AppendLine($"## GỢI Ý ĐIỂM ĐẾN THEO THÁNG {string.Join(", ", det.Months)}" + (det.Scope is null ? "" : det.Scope == "nuoc_ngoai" ? " (nước ngoài)" : " (trong nước)"));
            var ranked = list.Select(d => (D: d, Score: det.Months.Average(m => s.Thangs.FirstOrDefault(t => t.DiemDenId == d.Id && t.Thang == m)?.MucDo ?? 2)))
                .Where(x => x.Score >= 2.5).OrderByDescending(x => x.Score).ThenBy(x => x.D.PhamVi).Take(8).ToList();
            if (ranked.Count == 0) sb.AppendLine("- Không có điểm đến nào trong dữ liệu được đánh giá rất phù hợp cho thời gian này với điều kiện đã nêu.");
            foreach (var (d, _) in ranked)
            {
                shown.Add(d.Id);
                sb.AppendLine($"- {d.Ten} ({d.QuocGia}; {d.LoaiHinh.Replace(",", ", ")}): {d.MoTa} " +
                              string.Join("; ", det.Months.Select(m => MonthText(s, d.Id, m))) + "." + Foods(s, d, det));
            }
        }
        else if (det.Tags.Count > 0 || det.Scope is not null)
        {
            sb.AppendLine("## ĐIỂM ĐẾN PHÙ HỢP SỞ THÍCH" + (det.Tags.Count > 0 ? " (" + string.Join(", ", det.Tags) + ")" : ""));
            // Hỏi món ăn: ưu tiên điểm đến nổi tiếng ẩm thực để trải đủ vùng miền
            foreach (var d in (det.Intents.Contains("an_uong") ? list.OrderByDescending(d => d.LoaiHinh.Contains("am_thuc")) : list.AsEnumerable()).Take(10))
            {
                shown.Add(d.Id);
                var best = s.Thangs.Where(t => t.DiemDenId == d.Id && t.MucDo == 3).Select(t => t.Thang);
                sb.AppendLine($"- {d.Ten} ({d.QuocGia}): {d.MoTa} Tháng rất nên đi: {string.Join(", ", best)}. Chi phí tương đối: {Vnd(d.ChiPhi)}." + Foods(s, d, det));
            }
        }
        else
        {
            sb.AppendLine("## KẾT QUẢ TRA CỨU");
            sb.AppendLine("- Không nhận ra điểm đến, tháng hay sở thích cụ thể trong câu hỏi. Nếu khách hỏi về du lịch, hãy hỏi lại điểm đến, thời gian, số ngày hoặc sở thích; " +
                          "nếu khách hỏi điểm đến không có trong danh sách bên dưới thì nói chưa có dữ liệu.");
        }
        sb.AppendLine();
        return shown;
    }

    private static string BuoiText(string b) => b switch
    {
        "sang" => "hợp buổi sáng", "chieu" => "hợp buổi chiều", "toi" => "hợp buổi tối", "ca_ngay" => "cần cả ngày", _ => "buổi nào cũng được",
    };

    private static string LoaiText(string l) => l switch
    {
        "lich_su" => "lịch sử", "van_hoa" => "văn hóa", "thien_nhien" => "thiên nhiên", "bien" => "biển", "giai_tri" => "giải trí",
        "mua_sam" => "mua sắm", "tam_linh" => "tâm linh", "am_thuc" => "ẩm thực", _ => "check-in",
    };

    private static string MonText(string l) => l switch
    {
        "mon_chinh" => "món chính", "an_vat" => "ăn vặt", "do_uong" => "đồ uống", _ => "đặc sản mang về",
    };
}

/// <summary>
/// Xếp lịch trình theo số ngày từ danh sách địa điểm: điểm xa trung tâm hoặc cần cả ngày được dành nguyên một ngày;
/// các điểm còn lại gom theo khu vực, ưu tiên điểm nổi bật, mỗi ngày tối đa khoảng 7 giờ ban ngày và 3 giờ buổi tối.
/// </summary>
public static class ItineraryBuilder
{
    private const double DayCapacity = 7.0, EveningCapacity = 3.0;

    public static List<string> Build(IReadOnlyList<DiaDiem> places, int days)
    {
        var lines = new List<string>();
        // Tour nhiều ngày (ví dụ thám hiểm hang Sơn Đoòng) không xếp vào lịch trình thông thường
        var multiDay = places.Where(p => p.Gio > 12).ToList();
        var sorted = places.Except(multiDay).OrderBy(p => p.UuTien).ThenByDescending(p => p.Gio).ToList();
        var dayTrips = sorted.Where(p => p.NgoaiThanh && (p.Gio >= 4 || p.Buoi == "ca_ngay")).ToList();
        var maxTrips = days >= 3 ? days - 2 : days == 2 ? 1 : 0;
        // Chuyến ngắn chỉ dành ngày đi xa cho điểm ưu tiên cao: 2 ngày chỉ ưu tiên 1, 3 ngày ưu tiên 1-2
        var chosenTrips = dayTrips.Where(p => days >= 4 || p.UuTien <= days - 1).Take(maxTrips).ToList();
        var pool = sorted.Where(p => !chosenTrips.Contains(p) && !(dayTrips.Contains(p))).ToList();
        // Điểm cả ngày nhưng không xa trung tâm (ví dụ du thuyền, khu vui chơi): xử lý như ngày riêng nếu còn ngày trống
        var fullDay = pool.Where(p => p.Buoi == "ca_ngay").ToList();
        pool = pool.Except(fullDay).ToList();

        var cityDays = new List<List<DiaDiem>>();
        var slotsForCity = days - chosenTrips.Count;
        var fullDaysUsed = new List<DiaDiem>();
        // Giữ đủ ngày thường cho các điểm ưu tiên 1-2 (ban ngày theo tổng giờ, buổi tối mỗi ngày một điểm) trước khi dành ngày trọn gói
        var important = pool.Where(p => p.UuTien <= 2).ToList();
        var needDays = Math.Max(pool.Count > 0 ? 1 : 0, Math.Max(
            (int)Math.Ceiling(important.Where(p => p.Buoi != "toi").Sum(p => p.Gio) / DayCapacity),
            important.Count(p => p.Buoi == "toi")));
        foreach (var f in fullDay)
        {
            // Điểm trọn ngày ưu tiên 1 chỉ cần chừa lại một ngày thường; ưu tiên thấp hơn phải chừa đủ ngày cho điểm quan trọng
            var keep = f.UuTien == 1 ? (pool.Count > 0 ? 1 : 0) : needDays;
            if (fullDaysUsed.Count >= slotsForCity - keep) break;
            fullDaysUsed.Add(f);
        }
        var normalDays = slotsForCity - fullDaysUsed.Count;
        var totalHours = pool.Where(p => p.Buoi != "toi").Sum(p => p.Gio);
        var perDay = normalDays <= 0 ? DayCapacity : Math.Min(DayCapacity, Math.Max(3.5, totalHours / normalDays + 0.5));
        var eveningItems = pool.Count(p => p.Buoi == "toi");
        var eveningPerDay = EveningCapacity; // mỗi tối tối đa khoảng 3 giờ (thường là một điểm)
        for (var i = 0; i < normalDays; i++)
        {
            var day = new List<DiaDiem>();
            double used = 0, evening = 0;
            var seed = pool.FirstOrDefault();
            if (seed is null) break;
            bool Fits(DiaDiem p) => p.Buoi == "toi" ? evening + p.Gio <= (i == normalDays - 1 ? EveningCapacity : eveningPerDay)
                                                    : used + p.Gio <= (i == normalDays - 1 ? DayCapacity : perDay);
            void Take(DiaDiem p) { day.Add(p); pool.Remove(p); if (p.Buoi == "toi") evening += p.Gio; else used += p.Gio; }
            Take(seed);
            // Ngày ở khu xa trung tâm: ghép các điểm cùng khu trong sức chứa của cả ngày (đã đi xa thì đi hết khu đó)
            bool FitsSameArea(DiaDiem p) => !seed.NgoaiThanh ? Fits(p)
                : p.Buoi == "toi" ? evening + p.Gio <= EveningCapacity : used + p.Gio <= DayCapacity;
            foreach (var p in pool.Where(p => p.KhuVuc == seed.KhuVuc).ToList()) if (FitsSameArea(p)) Take(p);
            // Điểm xa trung tâm chỉ ghép với điểm cùng khu vực, không ghép vào ngày ở khu khác
            foreach (var p in pool.Where(p => p.UuTien <= 2 && !p.NgoaiThanh && !seed.NgoaiThanh).ToList()) if (Fits(p)) Take(p);
            // Ngày cuối lấp chỗ trống: trước hết điểm gần trung tâm hoặc cùng khu vực, còn chỗ mới thêm điểm xa
            if (i == normalDays - 1)
            {
                foreach (var p in pool.Where(p => !p.NgoaiThanh || p.KhuVuc == seed.KhuVuc).ToList()) if (Fits(p)) Take(p);
                // Điểm xa: chỉ thêm các điểm cùng một khu vực, không chạy nhiều hướng trong một ngày
                string? farArea = seed.NgoaiThanh ? seed.KhuVuc : null;
                foreach (var p in pool.ToList())
                {
                    if (p.NgoaiThanh && farArea is not null && p.KhuVuc != farArea) continue;
                    if (Fits(p)) { Take(p); if (p.NgoaiThanh) farArea ??= p.KhuVuc; }
                }
            }
            cityDays.Add(day);
        }

        // Ngày còn quá trống (dưới 4 giờ tham quan ban ngày) trong khi vẫn còn điểm ngắn chưa xếp, thường gặp ở tỉnh có các điểm rải rác:
        // ghép thêm điểm cùng vùng trước, rồi tối đa một vùng khác, tổng không quá 6,5 giờ
        static double DayHours(List<DiaDiem> d) => d.Where(p => p.Buoi != "toi").Sum(p => p.Gio);
        foreach (var day in cityDays)
        {
            var otherArea = false;
            while (DayHours(day) < 4)
            {
                var roots = day.Select(p => Area(p.KhuVuc)).ToHashSet();
                var next = pool.Where(p => p.Buoi is not ("toi" or "ca_ngay") && p.Gio < 4 && DayHours(day) + p.Gio <= 6.5
                                           && (roots.Contains(Area(p.KhuVuc)) || !otherArea))
                    .OrderBy(p => roots.Contains(Area(p.KhuVuc)) ? 0 : 1).ThenBy(p => p.UuTien).FirstOrDefault();
                if (next is null) break;
                if (!roots.Contains(Area(next.KhuVuc))) otherArea = true;
                day.Add(next); pool.Remove(next);
            }
        }

        // Ngày chỉ có điểm buổi tối (ví dụ Hồng Kông ngày 3) mà còn điểm trọn ngày chưa xếp (Disneyland): đưa vào ban ngày
        foreach (var day in cityDays.Where(d => DayHours(d) == 0))
        {
            var full = fullDay.Except(fullDaysUsed).Concat(dayTrips.Except(chosenTrips)).OrderBy(p => p.UuTien).FirstOrDefault(p => p.Gio <= 8);
            if (full is null) break;
            day.Add(full);
            if (fullDay.Contains(full)) fullDaysUsed.Add(full); else chosenTrips.Add(full);
        }
        var placedInCity = cityDays.SelectMany(d => d).ToHashSet();

        // Thứ tự ngày: ngày thường đầu tiên, sau đó xen kẽ các ngày đi xa và ngày trọn gói
        // Ngày có điểm xa trung tâm thì không gọi là "trong thành phố"
        static string CityLabel(List<DiaDiem> day) =>
            day.All(p => p.NgoaiThanh) ? "xa trung tâm" : day.Any(p => p.NgoaiThanh) ? "trong và ngoài trung tâm" : "trong thành phố";
        var schedule = new List<(string Title, List<DiaDiem> Items)>();
        var specials = chosenTrips.Where(t => !placedInCity.Contains(t)).Select(t => ("đi xa trung tâm", new List<DiaDiem> { t }))
            .Concat(fullDaysUsed.Where(f => !placedInCity.Contains(f)).Select(f => ("dành trọn ngày", new List<DiaDiem> { f }))).ToList();
        if (cityDays.Count > 0) { schedule.Add((CityLabel(cityDays[0]), cityDays[0])); cityDays.RemoveAt(0); }
        while (specials.Count > 0 || cityDays.Count > 0)
        {
            if (specials.Count > 0) { schedule.Add(specials[0]); specials.RemoveAt(0); }
            if (cityDays.Count > 0) { schedule.Add((CityLabel(cityDays[0]), cityDays[0])); cityDays.RemoveAt(0); }
        }

        var n = 1;
        foreach (var (title, items) in schedule.Where(x => x.Items.Count > 0))
        {
            var areas = string.Join(", ", items.Select(p => p.KhuVuc).Distinct());
            var parts = new List<string>();
            double acc = 0;
            var ordered = items.OrderBy(p => Order(p.Buoi)).ToList();
            var dayHours = ordered.Where(p => p.Buoi != "toi").Sum(p => p.Gio);
            // Buổi sáng chứa khoảng nửa thời lượng của ngày (tối đa 3,5 giờ), phần còn lại sang buổi chiều
            var morningCap = Math.Min(3.5, Math.Max(dayHours / 2, ordered.FirstOrDefault(p => p.Buoi != "toi")?.Gio ?? 0));
            var hasAfternoon = false;
            foreach (var p in ordered)
            {
                string slot = p.Buoi switch
                {
                    "toi" => "Tối", "ca_ngay" => "Cả ngày", "chieu" => "Chiều", "sang" => "Sáng", _ => acc < morningCap ? "Sáng" : "Chiều",
                };
                // Không dồn quá 4 giờ vào buổi sáng; ngày có từ hai điểm trở lên thì điểm cuối sang buổi chiều
                if (slot == "Sáng" && acc > 0 && (acc + p.Gio > 4 || !hasAfternoon && ReferenceEquals(p, ordered.Last(x => x.Buoi != "toi")) && p.Buoi != "sang"))
                    slot = "Chiều";
                if (slot == "Chiều") hasAfternoon = true;
                if (p.Buoi != "toi") acc += p.Gio;
                parts.Add($"{slot}: {p.Ten} (khoảng {p.Gio.ToString("0.#", CultureInfo.InvariantCulture)} giờ)");
            }
            // Ghi rõ buổi trống để mô hình không bỏ lửng (lần chạy v1.8.3: Tokyo ngày 1 không có buổi chiều)
            if (!parts.Any(x => x.StartsWith("Cả ngày")))
            {
                if (!parts.Any(x => x.StartsWith("Sáng"))) parts.Insert(0, "Sáng: tự do");
                if (!parts.Any(x => x.StartsWith("Chiều"))) parts.Insert(parts.FindLastIndex(x => x.StartsWith("Sáng")) + 1, "Chiều: tự do");
            }
            lines.Add($"- Ngày {n} ({title}; khu vực {areas}): " + string.Join("; ", parts));
            n++;
        }
        for (; n <= days; n++) lines.Add($"- Ngày {n}: thời gian tự do, nghỉ ngơi, ăn uống, mua sắm hoặc quay lại điểm yêu thích.");
        var left = pool.Concat(dayTrips.Except(chosenTrips)).Concat(fullDay.Except(fullDaysUsed)).ToList();
        if (left.Count > 0) lines.Add("- Chưa xếp vào lịch (có thể thay thế nếu thêm ngày): " + string.Join(", ", left.Select(p => p.Ten)));
        if (multiDay.Count > 0) lines.Add("- Tour nhiều ngày, đặt riêng (không nằm trong lịch trên): " + string.Join(", ", multiDay.Select(p => p.Ten)));
        return lines;
    }

    // "Vĩnh Linh (ven biển, ...)" và "Vĩnh Linh – Gio Linh (...)" cùng vùng "Vĩnh Linh"
    private static string Area(string khuVuc) => Regex.Split(khuVuc, @"\s*[(,–]|\s-\s")[0].Trim();

    private static int Order(string buoi) => buoi switch { "ca_ngay" => 0, "sang" => 1, "bat_ky" => 2, "chieu" => 3, _ => 4 };
}
