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

    public static string Vnd(int level) => level switch { 1 => "tiết kiệm", 2 => "trung bình", _ => "cao" };

    // ---------- Nhận diện ----------
    public record Detected(List<DiemDen> Destinations, List<string> CountriesFound, List<int> Months, int? Days,
        HashSet<string> Intents, HashSet<string> Tags, string? Scope, bool FromPrevious)
    {
        /// <summary>Vùng miền khách hỏi ("Tây Nguyên nên đi đâu").</summary>
        public QuestionParser.Region? Region { get; init; }
        /// <summary>Khách hỏi nơi lân cận của điểm đến này ("gần Hà Nội có gì chơi").</summary>
        public DiemDen? Near { get; init; }
        /// <summary>Nơi xuất phát ("từ Hà Nội đi Sa Pa").</summary>
        public DiemDen? Origin { get; init; }
        /// <summary>Địa điểm tham quan được gọi đúng tên trong câu hỏi.</summary>
        public List<DiaDiem> Places { get; init; } = [];
        /// <summary>Tỉnh, thành được hỏi theo tên (tên mới hoặc tên cũ trước 01/07/2025).</summary>
        public List<TinhThanh> Provinces { get; init; } = [];
        public int? DaysAsked { get; init; }
        /// <summary>Khách muốn chọn một trong nhiều nơi ("Sa Pa hay Mộc Châu").</summary>
        public bool Compare { get; init; }
        public Profile Khach { get; init; } = new();
    }

    /// <summary>Những điều khách đã cho biết trong cả cuộc trò chuyện (câu mới nhất được ưu tiên).</summary>
    public sealed record Profile(int? People = null, long? Budget = null, int? Days = null)
    {
        public List<string> Companions { get; init; } = [];
        public List<int> Months { get; init; } = [];
        public int? PriceLevel { get; init; }   // 1 tiết kiệm, 3 cao cấp
        public string? Text()
        {
            var parts = new List<string>();
            if (People is not null) parts.Add($"{People} người");
            if (Companions.Count > 0) parts.Add("đi cùng: " + string.Join(", ", Companions));
            if (Months.Count > 0) parts.Add("tháng dự định: " + string.Join(", ", Months));
            if (Days is not null) parts.Add($"số ngày dự định: {Days}");
            if (Budget is not null) parts.Add("ngân sách khách nêu: " + QuestionParser.BudgetText(Budget.Value));
            if (PriceLevel is not null) parts.Add(PriceLevel == 1 ? "muốn tiết kiệm" : "muốn cao cấp");
            return parts.Count == 0 ? null : string.Join("; ", parts);
        }
    }

    // Cụm từ thường gặp chứa tên một điểm đến nhưng không nói về điểm đến đó
    internal static readonly string[] NotDestinations =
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
        => FindNames(s, question, countries).Select(f => f.D).ToList();

    /// <summary>Tên điểm đến trong câu, kèm vị trí (thứ tự từ bắt đầu, số từ).</summary>
    private static List<(int Start, int Words, string Phrase, DiemDen D)> FindNames(TravelSnapshot s, string question, List<string> countries)
    {
        var norm = TextUtil.Normalize(question);
        var surface = TextUtil.SurfaceTokens(question);
        var found = new List<(int Pos, string Phrase, DiemDen D)>();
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
                // "Hà Đông Hà Nội" không phải Đông Hà (Quảng Trị)
                if (phrase == "dong ha" && norm.AsSpan(0, idx + 1).EndsWith(" ha ") && norm.AsSpan(idx + 1 + phrase.Length).StartsWith(" noi ")) continue;
                for (var i = idx + 1; i < idx + 1 + phrase.Length; i++) taken[i] = true;
                if (id != 0 && found.All(f => f.D.Id != id)) found.Add((idx, phrase, s.DiemDens.First(x => x.Id == id)));
            }
        }
        foreach (var (key, c) in Countries)
            if (TextUtil.HasPhrase(norm, key) && !countries.Contains(c)) countries.Add(c);
        foreach (var (rx, c) in CountryPatterns)
            if (rx.IsMatch(norm) && !countries.Contains(c)) countries.Add(c);
        return found.OrderBy(f => f.Pos).Select(f => (norm.AsSpan(0, f.Pos + 1).Count(' ') - 1, f.Phrase.AsSpan().Count(' ') + 1, f.Phrase, f.D)).ToList();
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

    private static string Word(string[] norm, int i) => i >= 0 && i < norm.Length ? norm[i] : "";
    private static bool HasAny(string norm, params string[] phrases) => phrases.Any(p => TextUtil.HasPhrase(norm, p));

    // Nhắc lại nơi đang nói tới mà không gọi tên
    private static readonly string[] Anaphora = { "noi do", "o do", "cho do", "den do", "diem do", "tren do", "vung do", "tinh do", "cho nay", "noi nay", "o day", "ngoai do", "trong do", "di do" };
    private static readonly string[] AskWhere = { "di dau", "di noi nao", "di cho nao", "diem den nao", "noi nao", "dia diem nao khac", "goi y noi", "goi y diem den", "cho khac", "noi khac" };
    private static readonly Regex ShortFollowUp = new(@"^ (?:con|the con|the|vay|vay con|the thi|con neu|neu) |^ (?:tiep tuc|tiep di|viet tiep|noi tiep)|(?: thi sao| duoc khong| on khong| sao) $", RegexOptions.Compiled);

    private sealed record Parsed(string Norm, List<DiemDen> Dest, List<string> Countries, HashSet<string> Intents, HashSet<string> Tags, List<int> Months, int? Days,
        QuestionParser.Region? Region, DiemDen? Near, DiemDen? Origin, List<DiaDiem> Places);

    /// <summary>Đọc riêng một câu, chưa xét ngữ cảnh trò chuyện.</summary>
    private static Parsed Parse(TravelSnapshot s, string question, DateTime now)
    {
        var norm = TextUtil.Normalize(question);
        var words = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var countries = new List<string>();
        var names = FindNames(s, question, countries);
        if (names.Count == 0 && countries.Count == 0 && KhanCap.NuocGoiTat(question) is { } goiTat) countries.Add(goiTat);
        var region = QuestionParser.FindRegion(question);
        // "miền Tây" vừa là tên gọi khác của Cần Thơ vừa là tên vùng: hiểu là vùng
        if (region is not null) names.RemoveAll(n => region.Ask.Contains(n.Phrase));

        // Địa điểm được gọi đúng tên: thêm điểm đến chứa địa điểm đó
        var places = new List<DiaDiem>();
        foreach (var hit in QuestionParser.Places(s, question))
        {
            var inside = names.Where(n => n.Start >= hit.Start && n.Start + n.Words <= hit.Start + hit.Length).ToList();
            var same = hit.Places.Where(p => names.Any(n => n.D.Id == p.DiemDenId)).ToList();
            var pick = same.Count > 0 ? same : hit.Places;
            if (same.Count == 0)
            {
                // Tên dài hơn chứa một tên điểm đến khác ("Nhà thờ Đức Bà Paris" không phải Sài Gòn): theo tên địa điểm
                if (inside.Any(n => n.Words == hit.Length)) continue;
                if (inside.Count > 0) { if (hit.Places.Select(p => p.DiemDenId).Distinct().Count() > 1) continue; foreach (var n in inside) names.Remove(n); }
                if (countries.Count == 0 && pick.Any(p => IsDomestic(s, p.DiemDenId))) pick = pick.Where(p => IsDomestic(s, p.DiemDenId)).ToList();
                // Đã có điểm đến khác mà tên địa điểm mơ hồ (nhiều tỉnh có): không đoán thêm
                if (names.Count > 0 && pick.Select(p => p.DiemDenId).Distinct().Count() > 1) continue;
                foreach (var id in pick.Select(p => p.DiemDenId).Distinct().Take(3))
                    names.Add((hit.Start, hit.Length, "", s.DiemDens.First(d => d.Id == id)));
            }
            places.AddRange(pick.Where(p => places.All(x => x.Id != p.Id)));
        }
        names = names.OrderBy(n => n.Start).ToList();

        // Nơi xuất phát và nơi lân cận
        DiemDen? origin = null, near = null;
        bool IsOrigin((int Start, int Words, string Phrase, DiemDen D) n) => n.Phrase.Length > 0
            && (Word(words, n.Start - 1) == "tu" || Word(words, n.Start - 1) == "o" && Word(words, n.Start - 2) is "minh" or "em" or "toi" or "nha" or "dang" or "song" or "phat"
                || Word(words, n.Start - 2) == "tu" && Word(words, n.Start - 1) is "tp" or "pho");
        foreach (var n in names.ToList())
        {
            var isOwnName = n.Phrase.Length > 0 && (TextUtil.Normalize(n.D.Ten).Trim() == n.Phrase || n.Phrase is "sai gon" or "tp hcm" or "tphcm" or "hcm" or "ha noi" or "hn" or "thu do");
            if (isOwnName && near is null && (Word(words, n.Start - 1) is "gan" or "quanh" || Word(words, n.Start - 2) + " " + Word(words, n.Start - 1) is "ngoai o" or "lan can" or "ngoai thanh" or "ven do"
                || Word(words, n.Start - 2) is "quanh" or "gan" && Word(words, n.Start - 1) is "tp" or "pho"))
            {
                if (names.Count(x => x.D.Id != n.D.Id) == 0) { near = n.D; names.Clear(); break; }
            }
            else if (IsOrigin(n))
            {
                if (names.Any(x => x.D.Id != n.D.Id) || countries.Any(c => c != "Việt Nam") || region is not null) { origin ??= n.D; names.Remove(n); }
                else if (HasAny(norm, AskWhere) || Word(words, n.Start - 1) == "o" && HasAny(norm, "muon di", "di bien", "tam bien", "leo nui", "di dao", "di choi xa")) { near = n.D; names.Clear(); break; }
            }
        }
        var dest = names.Select(n => n.D).DistinctBy(d => d.Id).ToList();

        var intents = Intents.Where(kv => kv.Value.Any(p => TextUtil.HasPhrase(norm, p))).Select(kv => kv.Key).ToHashSet();
        var tags = Tags.Where(kv => kv.Value.Any(p => TextUtil.HasPhrase(norm, p))).Select(kv => kv.Key).ToHashSet();
        var days = QuestionParser.Days(question);
        if (days is not null) intents.Add("lich_trinh");
        return new Parsed(norm, dest, countries, intents, tags, QuestionParser.Months(question, now), days, region, near, origin, places);
    }

    /// <summary>Nơi được nêu trong riêng một câu. DiaDiem: có gọi tên địa điểm tham quan; Nuoc: có tên nước ngoài; Khac: vùng, tỉnh, hoặc hỏi "gần" một điểm đến.</summary>
    internal static (List<DiemDen> DiemDens, bool DiaDiem, bool Nuoc, bool Khac) NeuNoi(TravelSnapshot s, string question)
    {
        var p = Parse(s, question, DateTime.Today);
        return (p.Dest, p.Places.Count > 0, p.Countries.Any(c => c != "Việt Nam"), p.Region is not null || p.Near is not null || p.Origin is not null || FindProvinces(s, question, p.Dest).Count > 0);
    }

    private static bool IsDomestic(TravelSnapshot s, int diemDenId) => s.DiemDens.First(d => d.Id == diemDenId).PhamVi == "trong_nuoc";

    public static Detected Detect(TravelSnapshot s, string question, IReadOnlyList<string> previous, DateTime now)
    {
        var q = Parse(s, question, now);
        var norm = q.Norm;
        var (dest, countries, intents, tags, months, days) = (q.Dest, q.Countries, q.Intents, q.Tags, q.Months, q.Days);
        var (region, near, places) = (q.Region, q.Near, q.Places);
        string? scope = HasAny(norm, "nuoc ngoai", "quoc te") ? "nuoc_ngoai" : HasAny(norm, "trong nuoc", "viet nam") ? "trong_nuoc" : null;
        var fromPrevious = false;
        var wordCount = norm.AsSpan().Count(' ') - 1;
        var anaphora = HasAny(norm, Anaphora);
        var followUp = wordCount <= 10 && ShortFollowUp.IsMatch(norm);
        var provinces = FindProvinces(s, question, dest);

        // Câu nối tiếp ("còn ăn gì?", "4 ngày thì sao?", "nơi đó tháng 10 thế nào?"): lấy điểm đến từ câu hỏi trước
        var noPlace = dest.Count == 0 && countries.Count == 0 && region is null && near is null && scope is null && provinces.Count == 0;
        if (noPlace && (anaphora || tags.Count == 0 && months.Count == 0 || intents.Count > 0 && months.Count == 0
                        || months.Count > 0 && !HasAny(norm, AskWhere)))
        {
            foreach (var prev in previous)
            {
                var p = Parse(s, prev, now);
                if (p.Dest.Count == 0 && p.Region is null && p.Near is null && p.Countries.All(c => c == "Việt Nam")) continue;
                dest = p.Dest; region = p.Region; near = p.Near; countries = p.Countries; fromPrevious = true;
                // "Giá vé bao nhiêu?" sau khi hỏi riêng một địa điểm: vẫn nói về địa điểm đó
                if (places.Count == 0) places = p.Places;
                if (days is null && intents.Contains("lich_trinh")) days = p.Days;
                if (TextUtil.HasPhrase(norm, "tiep tuc") || norm.StartsWith(" tiep ") || norm.StartsWith(" viet tiep "))
                { intents.UnionWith(p.Intents); days ??= p.Days; }
                else if (p.Region is not null || p.Near is not null) { tags.UnionWith(p.Tags); if (months.Count == 0) months = p.Months; }
                break;
            }
        }
        // "Còn Nha Trang thì sao?": nơi mới, nhưng hỏi cùng một ý với câu trước
        else if (!noPlace && followUp && intents.Count == 0 && tags.Count == 0 && months.Count == 0 && previous.Count > 0 && !HasAny(norm, AskHours))
        {
            var p = Parse(s, previous[0], now);
            intents.UnionWith(p.Intents); tags.UnionWith(p.Tags); months = p.Months; days = p.Days;
        }

        var all = previous.Prepend(question).ToList();
        T? Latest<T>(Func<string, T?> f) where T : struct => all.Select(f).FirstOrDefault(x => x is not null);
        var khach = new Profile(Latest(x => QuestionParser.People(x)), Latest(x => QuestionParser.Budget(x)), days ?? Latest(x => QuestionParser.Days(x)))
        {
            Companions = all.Select(QuestionParser.Companions).FirstOrDefault(c => c.Count > 0) ?? [],
            Months = months.Count > 0 ? months : all.Select(x => QuestionParser.Months(x, now)).FirstOrDefault(m => m.Count > 0) ?? [],
            PriceLevel = Latest(x => TextUtil.Normalize(x) is var n && HasAny(n, "tiet kiem", "gia re", "re thoi", "sinh vien", "it tien", "binh dan") ? 1
                : HasAny(n, "sang trong", "cao cap", "sang chanh", "nghi duong", "resort") ? 3 : (int?)null),
        };
        // Khách trả lời từng ý ("Mình thích núi" → "khoảng 3 ngày" → "tháng 10"): ghép sở thích, tháng, vùng đã nói trước đó
        if (dest.Count == 0 && countries.Count == 0 && near is null && previous.Count > 0 && places.Count == 0
            && (q.Days is not null || q.Months.Count > 0 || followUp || QuestionParser.Companions(question).Count > 0 || QuestionParser.Budget(question) is not null))
        {
            foreach (var p in previous.Take(4).Select(x => Parse(s, x, now)))
            {
                if (p.Dest.Count > 0) break;   // đã chuyển sang nói về một nơi cụ thể
                if (tags.Count == 0) tags.UnionWith(p.Tags);
                region ??= p.Region;
                if (months.Count == 0) months = p.Months;
            }
        }
        if (days is null && intents.Contains("lich_trinh") && !HasAny(norm, "may ngay", "bao nhieu ngay", "bao lau")) days = khach.Days;
        return new Detected(dest, countries, months, days is null ? null : Math.Clamp(days.Value, 1, QuestionParser.MaxDays), intents, tags, scope, fromPrevious)
        {
            Region = region, Near = near, Origin = q.Origin, Places = places, DaysAsked = days, Khach = khach, Provinces = provinces,
            Compare = dest.Count > 1 && HasAny(norm, "hay", "hoac", "so sanh", "hon", "khac nhau", "chon"),
        };
    }

    // ---------- 34 tỉnh, thành ----------
    private static readonly string[] AskProvince = { "sap nhap", "tinh nao", "tinh moi", "tinh cu", "34 tinh", "bao nhieu tinh", "thanh pho nao", "gop", "thuoc tinh" };

    /// <summary>Tỉnh, thành được gọi tên trong câu. Chỉ xét khi khách hỏi chuyện tỉnh, hoặc tên đó là tên tỉnh mới gồm nhiều tỉnh cũ.</summary>
    private static List<TinhThanh> FindProvinces(TravelSnapshot s, string question, List<DiemDen> dest)
    {
        var norm = TextUtil.Normalize(question);
        var surface = TextUtil.SurfaceTokens(question);
        var asks = HasAny(norm, AskProvince);
        var words = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Named(string name)
        {
            var key = TextUtil.Normalize(name).Trim();
            var form = TextUtil.SurfaceTokens(name);
            for (var i = 0; i + form.Length <= Math.Min(words.Length, surface.Length); i++)
                if (string.Join(' ', words, i, form.Length) == key && Enumerable.Range(0, form.Length).All(k => TextUtil.SameAccents(surface[i + k], form[k]) || TextUtil.IsBare(surface[i + k])))
                    return true;
            return false;
        }
        return s.TinhThanhs.Where(t => t.GomTinhCu.Count > 0 && Named(t.Ten) && dest.All(d => t.DiemDenIds.Contains(d.Id) && !TextUtil.Normalize(d.Ten).StartsWith(TextUtil.Normalize(t.Ten)))
                                       || asks && (Named(t.Ten) || t.GomTinhCu.Any(Named) || dest.Any(d => t.DiemDenIds.Contains(d.Id)))).Take(4).ToList();
    }

    /// <summary>"Tôi muốn xuống Sài Gòn": chỉ nêu một nơi, chưa hỏi ý nào.</summary>
    private static bool ChiNeuNoi(Detected det) => det is { Destinations.Count: 1, Intents.Count: 0, Months.Count: 0, Tags.Count: 0, Places.Count: 0, FromPrevious: false, Near: null, Compare: false };

    private static TinhThanh? ProvinceOf(TravelSnapshot s, int diemDenId) => s.TinhThanhs.FirstOrDefault(t => t.DiemDenIds.Contains(diemDenId));

    private static string ProvinceText(TinhThanh t) => (t.LaThanhPho ? "thành phố " : "tỉnh ") + t.Ten +
        (t.GomTinhCu.Count > 0 ? $" (gộp {t.Ten} và {string.Join(", ", t.GomTinhCu)} cũ từ 01/07/2025)" : " (không sáp nhập)");

    private static readonly Regex SoThanhPho = new(@" (?:co|gom) (?:may|bao nhieu) (?:tinh|thanh pho|tinh thanh) ", RegexOptions.Compiled);

    private static void AppendProvinces(StringBuilder sb, TravelSnapshot s, Detected det, string norm)
    {
        if (det.Provinces.Count > 0)
        {
            sb.AppendLine("## TỈNH, THÀNH SAU SÁP NHẬP 01/07/2025");
            foreach (var t in det.Provinces)
                sb.AppendLine($"- {t.Ten}: {ProvinceText(t)}; vùng {t.Vung}. {t.DacDiem} Khí hậu, mùa đẹp: {t.KhiHau} Điểm nổi bật: {t.DiemNoiBat} Món nên thử: {t.MonNenThu} " +
                              "Điểm đến có dữ liệu chi tiết: " + string.Join(", ", t.DiemDenIds.Select(id => s.DiemDens.First(d => d.Id == id).Ten)) + ".");
            sb.AppendLine();
        }
        else if (det.Destinations.Count == 0 && HasAny(norm, "sap nhap", "34 tinh", "bao nhieu tinh", "may tinh", "tinh moi", "cac tinh", "truc thuoc trung uong", "thanh pho trung uong") || SoThanhPho.IsMatch(norm) && (det.CountriesFound is [] or ["Việt Nam"]))
        {
            sb.AppendLine("## 34 TỈNH, THÀNH SAU SÁP NHẬP 01/07/2025 (trong ngoặc là các tỉnh cũ gộp thêm)");
            sb.AppendLine("- " + string.Join("; ", s.TinhThanhs.Select(t => t.Ten + (t.GomTinhCu.Count > 0 ? $" ({string.Join(", ", t.GomTinhCu)})" : ""))) + ".");
            sb.AppendLine($"- {s.TinhThanhs.Count(t => t.LaThanhPho)} thành phố trực thuộc trung ương: " + string.Join(", ", s.TinhThanhs.Where(t => t.LaThanhPho).Select(t => t.Ten)) + ".\n");
        }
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
    /// <param name="khu">Khu vực nhỏ hơn điểm đến mà khách hỏi ("Hà Đông" trong Hà Nội), xem <see cref="TimQuan.ChuanBi"/>.</param>
    /// <param name="quan">Khách đang hỏi quán ("quán cà phê ở Đà Lạt"), dù câu không có từ khóa ăn uống chung.</param>
    public static string Build(TravelSnapshot s, string question, IReadOnlyList<string> previousUserMessages, DateTime now,
        out IReadOnlyList<int> usedDestinationIds, TimQuan.KhuHoi? khu = null, TimQuan.YeuCau? quan = null)
    {
        // Khách ốm, gặp nạn, mất giấy tờ: chỉ đưa nơi trợ giúp; đang hỏi chuyện du lịch thì kèm thêm vào cuối
        var suCo = KhanCap.Doc(s, question, previousUserMessages, now, khu);
        if (suCo is { ChiHoTro: true }) { usedDestinationIds = []; return KhanCap.NguCanh(s, suCo, now); }
        var dl = BuildDuLich(s, question, previousUserMessages, now, khu, quan, out usedDestinationIds);
        return suCo is null ? dl : dl + "\n\n" + KhanCap.NguCanh(s, suCo, now);
    }

    private static string BuildDuLich(TravelSnapshot s, string question, IReadOnlyList<string> previousUserMessages, DateTime now,
        TimQuan.KhuHoi? khu, TimQuan.YeuCau? quan, out IReadOnlyList<int> usedDestinationIds)
    {
        var det = Detect(s, question, previousUserMessages, now);
        if (quan is not null && det.Intents.Count == 0) det.Intents.Add("an_uong");
        if (!(det.Destinations is [var noiHoi] && noiHoi.Id == khu?.DiemDen.Id)) khu = null;
        var norm = TextUtil.Normalize(question);
        var sb = new StringBuilder();
        sb.AppendLine($"Hôm nay: {now.ToString("dd/MM/yyyy", Inv)}.");
        sb.AppendLine("Nhận diện từ câu hỏi: điểm đến = " + (det.Destinations.Count > 0 ? string.Join(", ", det.Destinations.Select(d => d.Ten))
                : det.Near is not null ? $"chưa chọn (khách hỏi nơi gần {det.Near.Ten})"
                : det.Region is not null ? $"chưa chọn (khách hỏi cả vùng {det.Region.Ten})"
                : det.CountriesFound.Count > 0 ? "chưa chọn điểm cụ thể (khách hỏi theo quốc gia: giới thiệu các điểm đến của quốc gia đó bên dưới)" : "chưa rõ")
                      + (khu is not null ? $"; khu vực khách hỏi = {khu.Noi.TenGoi}" : "") + (det.FromPrevious ? " (hiểu theo câu hỏi trước của khách)" : "")
                      + (det.Places.Count > 0 ? "; địa điểm khách hỏi = " + string.Join(", ", det.Places.Select(p => p.Ten).Distinct().Take(4)) : "")
                      + (det.Origin is not null ? $"; xuất phát từ = {det.Origin.Ten}" : "")
                      + (det.CountriesFound.Count > 0 ? "; quốc gia = " + string.Join(", ", det.CountriesFound) : "")
                      + (det.Months.Count > 0 ? "; tháng = " + string.Join(", ", det.Months) : "")
                      + (det.Days is not null ? $"; số ngày = {det.Days}" : "")
                      + (det.Intents.Count > 0 ? "; ý định = " + string.Join(", ", det.Intents) : "")
                      + (det.Tags.Count > 0 ? "; sở thích = " + string.Join(", ", det.Tags) : "")
                      + (det.Compare ? "; khách đang so sánh các nơi" : "") + ".");
        if (det.Khach.Text() is { } hoSo) sb.AppendLine($"Khách đã cho biết (cả cuộc trò chuyện): {hoSo}.");
        if (det.DaysAsked > QuestionParser.MaxDays) sb.AppendLine($"Khách muốn đi {det.DaysAsked} ngày; hệ thống chỉ xếp lịch tối đa {QuestionParser.MaxDays} ngày.");
        if (khu is not null) { }
        else if (ChiNeuNoi(det))
            sb.AppendLine($"Khách mới chỉ nói muốn đi {det.Destinations[0].Ten}: trả lời đủ ý để khách hình dung được chuyến đi, gồm 3 đến 5 địa điểm nổi bật (mỗi nơi một dòng, nói có gì hay), " +
                          "2 đến 3 món nên thử, khu nên ở, thời điểm đẹp và số ngày gợi ý; kết bằng một câu hỏi về số ngày hoặc người đi cùng để lên lịch. Không nêu giá.");
        else if (det is { Destinations.Count: 0, CountriesFound.Count: 1, Intents.Count: 0, Months.Count: 0, Tags.Count: 0, Places.Count: 0, FromPrevious: false, Region: null, Days: null, Near: null } && det.CountriesFound[0] != "Việt Nam")
            sb.AppendLine($"Khách mới chỉ nói muốn đi {det.CountriesFound[0]}: gợi ý ngay 3 đến 4 điểm đến của nước này có trong dữ liệu (mỗi nơi một dòng: có gì hay, hợp với ai, tháng đẹp), rồi hỏi một câu về thời gian đi và số ngày. Không chỉ hỏi lại.");
        sb.AppendLine();
        if (khu is not null) sb.AppendLine(TimQuan.NguCanhKhu(s, khu, question, det.Intents.Contains("lich_trinh")));
        AppendProvinces(sb, s, det, norm);

        var dests = det.Destinations.Take(det.Compare || !det.Intents.Contains("lich_trinh") ? 3 : 4).ToList();
        if (dests.Count == 0 && det.Region is null && det.CountriesFound.Count > 0)
            dests = Rank(s, s.DiemDens.Where(d => det.CountriesFound.Contains(d.QuocGia) && d.QuocGia != "Việt Nam"), det, byMonth: false).ToList();

        // "Nhật Bản 7 ngày": xếp một tuyến qua 1 đến 3 nơi tiêu biểu, các nơi khác chỉ nêu tên
        var countryTour = new List<DiemDen>();
        if (det.Destinations.Count == 0 && det.Region is null && det.CountriesFound.Count == 1 && det.Days is { } tourDays && dests.Count > 0)
        {
            foreach (var d in dests)
                if (countryTour.Count == 0 || countryTour.Count < 3 && countryTour.Sum(x => x.NgayTu) + d.NgayTu <= tourDays) countryTour.Add(d);
        }

        // Quốc gia có nhiều điểm đến: chỉ trình bày chi tiết 8 điểm đầu, các điểm còn lại chỉ nêu tên để ngữ cảnh không quá dài
        var extraNames = new List<string>();
        if (countryTour.Count > 0)
        {
            extraNames = dests.Except(countryTour).Select(d => d.Ten).ToList();
            dests = countryTour;
        }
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
        {
            foreach (var d in dests)
            {
                AppendDestination(sb, s, d, det, compact: dests.Count > 1, khu, quan);
                if (dests.Count <= 2 && !ChiNeuNoi(det)) AppendCoSo(sb, s, d, det, norm, khu, quan);
            }
            if (det.Destinations.Count is > 0 and <= 2) recommended.AddRange(AppendAlternatives(sb, s, det, dests));
            if (det.Intents.Contains("lich_trinh") && !det.Compare && dests.Count is > 1 and <= 4)
                AppendTour(sb, s, dests, det, countryTour.Count > 0 ? "hệ thống đề xuất, khách có thể đổi" : "khách nêu", quan);
        }
        if (extraNames.Count > 0)
            sb.AppendLine($"## CÁC ĐIỂM ĐẾN KHÁC CÙNG QUỐC GIA (chưa nêu chi tiết, khách có thể hỏi riêng)\n- {string.Join(", ", extraNames)}\n");

        // RAG: đoạn mô tả, kinh nghiệm liên quan
        var ids = dests.Count > 0 ? dests.Select(d => d.Id).ToList() : recommended;
        var hits = dests.Count == 0 ? ContentSearch(s, question, norm, det) : GetRag(s).Search(norm, ids, k: 4);
        if (dests.Count == 0 && recommended.Count > 0)
            hits = hits.Take(4).Concat(GetRag(s).Search(norm, recommended, k: 3)).DistinctBy(h => h.Doc.Id).Take(6).ToList();
        usedDestinationIds = ids.Concat(recommended).Concat(hits.Where(h => h.Doc.DiemDenId is not null).Select(h => h.Doc.DiemDenId!.Value)).Distinct().ToList();
        sb.AppendLine("## ĐOẠN TÀI LIỆU LIÊN QUAN (truy xuất RAG, nguyên văn)");
        if (hits.Count == 0) sb.AppendLine("- Không có đoạn tài liệu đủ liên quan.");
        foreach (var (doc, score) in hits) sb.AppendLine($"- [{doc.TieuDe}] (độ liên quan {score:0.0}): {doc.NoiDung}");
        sb.AppendLine();

        // Đã biết khách hỏi nơi nào thì không cần danh sách 235 điểm đến (tiết kiệm khoảng 1.500 token mỗi lượt)
        if (det.Destinations.Count == 0)
        {
            sb.AppendLine("## DANH SÁCH ĐIỂM ĐẾN CÓ TRONG DỮ LIỆU (chỉ để biết phạm vi)");
            sb.AppendLine("- Trong nước: " + string.Join(", ", s.DiemDens.Where(d => d.PhamVi == "trong_nuoc").Select(d => d.Ten)));
            // Gom theo quốc gia cho ngắn gọn (160 điểm đến)
            sb.AppendLine("- Nước ngoài: " + string.Join("; ", s.DiemDens.Where(d => d.PhamVi == "nuoc_ngoai")
                .GroupBy(d => d.QuocGia).Select(g => $"{g.Key}: {string.Join(", ", g.Select(d => d.Ten))}")));
        }
        sb.AppendLine("## PHẠM VI SỐ LIỆU");
        sb.AppendLine("- Phần nhóm tự biên soạn KHÔNG có giá vé, giá phòng, giờ mở cửa; chi phí chỉ có mức tương đối (tiết kiệm, trung bình, cao). "
            + "Giá, giờ mở cửa, điện thoại chỉ có trong mục CƠ SỞ THAM KHẢO và phần [ ] của địa điểm lấy từ Wikivoyage (dữ liệu cũ, ghi năm cập nhật); không tự ước tính con số nào khác.");
        return sb.ToString().TrimEnd();
    }

    // Từ chung khi hỏi du lịch: không dùng để đánh giá đoạn tài liệu có đúng nội dung khách hỏi không
    private static readonly HashSet<string> CommonWords = new(("dau nao gi sao khong co duoc muon can hoi cho minh em anh chi ban toi nen di choi o den tu va voi hay hoac thich nhat dep ngon noi cho nhung cac mot hai ba thi la ma nhu the nay do " +
        "giup goi y tu van xem biet ve trong ngoai tren duoi nhieu it bao may ngay thang nam nguoi du lich dia diem diem tinh viet nam nuoc neu con cung rat hon kinh nghiem lich trinh ke hoach tham quan trai nghiem " +
        "gan xa noi tieng hap dan thu vi gioi thieu chuyen mua luc khi tai bi cua ve qua lai ra vao nua ah a nhe nha cuoi tuan lich ngan dai voi khoang tam loai mon an uong quan dac san").Split(' '));

    /// <summary>Tìm theo nội dung trên toàn kho khi chưa biết điểm đến ("làng gốm ở đâu", "săn mây ở đâu"). Chỉ nhận đoạn có đủ phần lớn từ riêng của câu hỏi.</summary>
    private static List<(TaiLieu Doc, double Score)> ContentSearch(TravelSnapshot s, string question, string norm, Detected det)
    {
        var words = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var surface = QuestionParser.Surface(question).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length != surface.Length) return [];
        // Từ riêng của câu hỏi, giữ dấu khi khách gõ có dấu (so cả dấu để "mây" không khớp "máy")
        var key = words.Zip(surface).Where(w => w.First.Length > 1 && !CommonWords.Contains(w.First) && !w.First.All(char.IsDigit)).DistinctBy(w => w.First).ToList();
        if (key.Count is 0 or > 8) return [];
        if (det.Region is not null) key.RemoveAll(w => det.Region.Ask.Any(a => a.Split(' ').Contains(w.First)));
        if (key.Count == 0 || det.Near is not null) return [];
        bool Allowed(TaiLieu t)
        {
            if (t.DiemDenId is null) return det.Scope != "nuoc_ngoai" && det.Region is null;
            var d = s.DiemDens.First(x => x.Id == t.DiemDenId);
            return (det.Scope is null || d.PhamVi == det.Scope) && (det.Region is null || QuestionParser.InRegion(d, det.Region))
                   && (det.CountriesFound.Count == 0 || det.CountriesFound.Contains(d.QuocGia));
        }
        return GetRag(s).Search(norm, Array.Empty<int>(), k: 60).Where(h => Allowed(h.Doc) && Covers(h.Doc)).Take(6).ToList();

        bool Covers(TaiLieu doc)
        {
            var text = QuestionParser.Surface(doc.TieuDe + " " + doc.NoiDung);
            var bare = TextUtil.Normalize(text);
            var n = key.Count(w => TextUtil.IsBare(w.Second.Normalize(NormalizationForm.FormD)) ? TextUtil.HasPhrase(bare, w.First) : text.Contains(" " + w.Second + " ", StringComparison.Ordinal));
            return key.Count == 1 ? n == 1 && key[0].First.Length >= 4 : n >= Math.Max(2, Math.Ceiling(key.Count * 0.66));
        }
    }

    // ---------- Xếp hạng, gợi ý ----------
    // Điểm đến quen thuộc, dùng để phá thế hòa khi nhiều nơi cùng phù hợp
    private static readonly string[] Popular = ("da_lat phu_quoc da_nang hoi_an sa_pa ha_long nha_trang hue ninh_binh ha_giang quy_nhon mui_ne moc_chau con_dao phong_nha phu_yen ha_noi tp_hcm vung_tau " +
        "can_tho cat_ba chau_doc buon_ma_thuot pu_luong cao_bang ly_son tam_dao mai_chau gia_lai mang_den lang_co ben_tre " +
        "bangkok tokyo seoul singapore bali kyoto osaka dai_bac hong_kong chiang_mai phuket siem_reap kuala_lumpur busan jeju luang_prabang paris london rome bac_kinh thuong_hai le_giang dubai istanbul sydney " +
        "barcelona amsterdam venice zurich prague sapporo ma_cao penang vang_vieng krabi manila boracay cebu delhi agra kathmandu cairo").Split(' ');

    private static double AvgLevel(TravelSnapshot s, int destId, IReadOnlyList<int> months) => months.Count == 0 ? 2
        : months.Average(m => s.Thangs.FirstOrDefault(t => t.DiemDenId == destId && t.Thang == m)?.MucDo ?? 2);

    private static IEnumerable<DiemDen> Rank(TravelSnapshot s, IEnumerable<DiemDen> list, Detected det, bool byMonth = true)
    {
        var tags = det.Tags;
        double Score(DiemDen d)
        {
            var score = 0.0;
            if (byMonth) score += 4 * AvgLevel(s, d.Id, det.Months);
            else if (det.Months.Count > 0) score += AvgLevel(s, d.Id, det.Months);
            score += 1.5 * tags.Count(t => d.LoaiHinh.Split(',').Contains(t));
            if (det.Khach.PriceLevel is { } level) score += level == 1 ? (3 - d.ChiPhi) * 0.8 : (d.ChiPhi - 1) * 0.8;
            foreach (var c in det.Khach.Companions)
                if (s.LuuTrus.Any(o => o.DiemDenId == d.Id && QuestionParser.CompanionFit(c).Any(f => o.PhuHop.Contains(f, StringComparison.OrdinalIgnoreCase)))) score += 0.6;
            // Đi với trẻ nhỏ, người lớn tuổi: giảm điểm nơi chủ yếu là đèo dốc, leo núi
            if (det.Khach.Companions.Any(c => c is "gia đình có trẻ nhỏ" or "người lớn tuổi") && d.Ma is "ha_giang" or "cao_bang" or "lai_chau" or "yen_bai" or "con_minh") score -= 1;
            if (byMonth && det.Days is { } n) score -= Math.Max(0, d.NgayTu - n) * 0.5;
            var p = Array.IndexOf(Popular, d.Ma);
            if (det.Region is { Ma.Length: > 0 } && Array.IndexOf(det.Region.Ma, d.Ma) is >= 0 and var r) p = r;
            return score + (p < 0 ? 0 : Math.Max(0.1, 1 - p * 0.02));
        }
        return list.Select(d => (D: d, S: Score(d))).OrderByDescending(x => x.S).ThenBy(x => x.D.Id).Select(x => x.D);
    }

    /// <summary>Tháng khách hỏi không hợp với nơi đã chọn: gợi ý nơi cùng kiểu, rất nên đi trong tháng đó.</summary>
    private static List<int> AppendAlternatives(StringBuilder sb, TravelSnapshot s, Detected det, List<DiemDen> dests)
    {
        var shown = new List<int>();
        if (det.Months.Count is 0 or > 4) return shown;
        foreach (var d in dests.Where(d => AvgLevel(s, d.Id, det.Months) < 1.9))
        {
            var tags = d.LoaiHinh.Split(',');
            var alt = Rank(s, s.DiemDens.Where(x => x.Id != d.Id && x.PhamVi == d.PhamVi && dests.All(y => y.Id != x.Id) && AvgLevel(s, x.Id, det.Months) >= 2.9
                            && tags.Any(t => t is "bien" or "nui" ? x.LoaiHinh.Split(',').Contains(t) : false)), det).Take(3).ToList();
            if (alt.Count == 0) alt = Rank(s, s.DiemDens.Where(x => x.Id != d.Id && x.PhamVi == d.PhamVi && AvgLevel(s, x.Id, det.Months) >= 2.9
                            && tags.Any(t => x.LoaiHinh.Split(',').Contains(t))), det).Take(3).ToList();
            if (alt.Count == 0) continue;
            sb.AppendLine($"## NƠI THAY THẾ CHO {d.Ten.ToUpperInvariant()} TRONG THÁNG {string.Join(", ", det.Months)} (cùng kiểu, tháng này rất nên đi)");
            foreach (var x in alt)
            {
                shown.Add(x.Id);
                sb.AppendLine($"- {x.Ten}: {x.MoTa} " + string.Join("; ", det.Months.Select(m => MonthText(s, x.Id, m))) + ".");
            }
            sb.AppendLine();
        }
        return shown;
    }

    private static readonly Regex DayLine = new(@"^- Ngày (\d+)", RegexOptions.Compiled);

    /// <summary>Lịch trình qua nhiều điểm đến: chia ngày theo số ngày gợi ý của từng nơi, giữ thứ tự cho trước.</summary>
    private static void AppendTour(StringBuilder sb, TravelSnapshot s, List<DiemDen> dests, Detected det, string orderBy, TimQuan.YeuCau? quan = null)
    {
        var total = det.Days ?? Math.Min(QuestionParser.MaxDays, dests.Sum(d => d.NgayTu));
        var skipped = dests.Skip(total).ToList();
        dests = dests.Take(total).ToList();
        // Mỗi nơi ít nhất 1 ngày; ngày còn lại lần lượt cho nơi còn thiếu nhiều nhất so với số ngày gợi ý
        var share = dests.Select(_ => 1).ToArray();
        for (var left = total - dests.Count; left > 0; left--)
        {
            var best = Enumerable.Range(0, dests.Count).OrderByDescending(i => share[i] < dests[i].NgayTu ? 10 + dests[i].NgayTu - share[i] : (double)dests[i].NgayDen / share[i]).First();
            share[best]++;
        }
        sb.AppendLine($"## LỊCH TRÌNH GỢI Ý {total} NGÀY QUA {string.Join(", ", dests.Select(d => d.Ten.ToUpperInvariant()))} (hệ thống xếp từ CSDL; thứ tự theo {orderBy})");
        if (skipped.Count > 0) sb.AppendLine($"- {total} ngày không đủ cho tất cả; chưa xếp: {string.Join(", ", skipped.Select(d => d.Ten))}.");
        if (total < dests.Sum(d => d.NgayTu))
            sb.AppendLine($"- Lưu ý: lịch khá gấp, số ngày gợi ý tối thiểu là {string.Join(", ", dests.Select(d => $"{d.Ten} {d.NgayTu}"))} ngày. Nên nói với khách có thể bớt nơi hoặc thêm ngày.");
        var n = 0;
        for (var i = 0; i < dests.Count; i++)
        {
            var d = dests[i];
            if (i > 0)
            {
                var km = QuestionParser.Km(s, dests[i - 1].Id, d.Id);
                sb.AppendLine($"- Chuyển từ {dests[i - 1].Ten} sang {d.Ten}" + (km is null ? "" : $" (cách khoảng {Math.Max(5, Math.Round(km.Value / 5) * 5):0} km đường chim bay, đường đi thực tế dài hơn)")
                              + $" vào sáng Ngày {n + 1} hoặc tối hôm trước. Cách đi đến {d.Ten}: {d.DiChuyen}");
            }
            foreach (var line in ItineraryBuilder.Build(s.DiaDiems.Where(x => x.DiemDenId == d.Id).ToList(), share[i], Capacity(det), TimQuan.XepBuaAn(s, quan, d)))
                sb.AppendLine(DayLine.IsMatch(line) ? DayLine.Replace(line, m => $"- Ngày {n + int.Parse(m.Groups[1].Value)} ở {d.Ten}") : $"{line.Replace("- Chưa xếp", $"- {d.Ten}, chưa xếp").Replace("- Chuyến nhiều", $"- {d.Ten}, chuyến nhiều")}");
            n += share[i];
        }
        sb.AppendLine();
    }

    /// <summary>Giờ tham quan tối đa mỗi ngày: đi với trẻ nhỏ, người lớn tuổi thì lịch nhẹ hơn.</summary>
    private static double Capacity(Detected det) => det.Khach.Companions.Any(c => c is "gia đình có trẻ nhỏ" or "người lớn tuổi") ? 5.5 : 7.0;

    private static string MonthText(TravelSnapshot s, int destId, int m)
    {
        var t = s.Thangs.FirstOrDefault(x => x.DiemDenId == destId && x.Thang == m);
        if (t is null) return $"tháng {m}: không có dữ liệu";
        var level = t.MucDo switch { 3 => "rất nên đi", 2 => "đi được", _ => "không khuyến khích" };
        return $"tháng {m}: {level}" + (string.IsNullOrWhiteSpace(t.GhiChu) ? "" : $" ({t.GhiChu})");
    }

    private static void AppendDestination(StringBuilder sb, TravelSnapshot s, DiemDen d, Detected det, bool compact, TimQuan.KhuHoi? khu = null, TimQuan.YeuCau? quan = null)
    {
        var all = det.Intents.Count == 0;   // câu hỏi chung về điểm đến: đưa đủ các mục chính
        sb.AppendLine($"## ĐIỂM ĐẾN: {d.Ten} ({d.QuocGia}, {d.Vung})");
        sb.AppendLine($"- Mô tả: {d.MoTa}");
        if (ProvinceOf(s, d.Id) is { } tinh) sb.AppendLine($"- Thuộc: {ProvinceText(tinh)}.");
        sb.AppendLine($"- Khí hậu: {d.KhiHau}");
        sb.AppendLine($"- Số ngày gợi ý: {d.NgayTu} đến {d.NgayDen} ngày. Mức chi phí tương đối: {Vnd(d.ChiPhi)}.");
        if (all || det.Intents.Contains("di_chuyen") || det.Intents.Contains("lich_trinh") || det.Origin is not null)
            sb.AppendLine($"- Di chuyển: {d.DiChuyen}" + (det.Origin is not null && QuestionParser.Km(s, det.Origin.Id, d.Id) is { } km
                ? $" Cách {det.Origin.Ten} khoảng {Math.Round(km / 10) * 10:0} km đường chim bay (đường đi thực tế dài hơn)." : ""));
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
        if (khu is not null) shownPlaces = TimQuan.DiaDiemKhu(s, khu);
        sb.AppendLine("### Địa điểm tham quan" + (khu is not null ? $" (ở {khu.Noi.TenGoi} và gần đó)" : wantPlaces && !compact ? "" : " (chỉ các điểm nổi bật)"));
        var asked = det.Places.Where(x => x.DiemDenId == d.Id).ToList();
        shownPlaces = asked.Concat(shownPlaces.Where(x => asked.All(a => a.Id != x.Id))).ToList();
        foreach (var x in shownPlaces)
            sb.AppendLine($"- {(asked.Contains(x) ? "(ĐỊA ĐIỂM KHÁCH HỎI) " : "")}{x.Ten} [{LoaiText(x.Loai)}; khu vực {x.KhuVuc}; {(x.Gio > 12 ? "chuyến nhiều ngày" : $"khoảng {x.Gio.ToString("0.#", Inv)} giờ")}; {BuoiText(x.Buoi)}; ưu tiên {x.UuTien}"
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
        if (det.Intents.Contains("lich_trinh") && khu is not null)
        {
            sb.AppendLine($"### LỊCH TRÌNH GỢI Ý QUANH {khu.Noi.TenGoi.ToUpper(CultureInfo.GetCultureInfo("vi-VN"))}, {det.Days ?? 1} NGÀY (hệ thống xếp từ CSDL: nơi ngay khu vực này trước, rồi tới nơi gần)");
            foreach (var line in TimQuan.LichQuanh(s, khu, det.Days ?? 1, Capacity(det), TimQuan.XepBuaAn(s, quan, d, khu))) sb.AppendLine(line);
        }
        else if (det.Intents.Contains("lich_trinh") && !compact)
        {
            var days = det.Days ?? d.NgayTu;
            sb.AppendLine($"### LỊCH TRÌNH GỢI Ý {days} NGÀY (hệ thống xếp từ CSDL theo ưu tiên, khu vực và thời lượng)");
            if (days < d.NgayTu) sb.AppendLine($"- Lưu ý: số ngày khách chọn ít hơn mức gợi ý tối thiểu ({d.NgayTu} ngày), lịch trình sẽ khá dày.");
            if (days > d.NgayDen)
            {
                var near = s.DiemDens.Where(x => x.Id != d.Id).Select(x => (D: x, Km: QuestionParser.Km(s, d.Id, x.Id))).Where(x => x.Km <= 200).OrderBy(x => x.Km).Take(4).ToList();
                sb.AppendLine($"- Lưu ý: {d.Ten} thường đi {d.NgayTu} đến {d.NgayDen} ngày" + (near.Count == 0 ? "." :
                    "; còn dư ngày thì nên kết hợp nơi gần: " + string.Join(", ", near.Select(x => $"{x.D.Ten} (khoảng {Math.Round(x.Km!.Value / 5) * 5:0} km đường chim bay)")) + "."));
            }
            if (Capacity(det) < 7) sb.AppendLine("- Lịch đã giảm số giờ mỗi ngày vì đi cùng trẻ nhỏ hoặc người lớn tuổi.");
            foreach (var line in ItineraryBuilder.Build(places, days, Capacity(det), TimQuan.XepBuaAn(s, quan, d))) sb.AppendLine(line);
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
    private static readonly HashSet<string> CommonPairs = ["nha hang", "khach san", "quan an", "ca phe", "viet nam", "night market", "the best", "du lich", "trung tam", "da lat", "ha noi", "sai gon", "gia re"];
    // Địa danh Việt Nam được Wikivoyage ghi bằng tên tiếng Anh
    private static readonly (string Vi, string En)[] PlaceNamesEn =
    {
        ("dinh doc lap", "independence palace reunification palace"), ("dinh thong nhat", "independence palace reunification palace"),
        ("nha tho duc ba", "notre dame cathedral"), ("bao tang chung tich", "war remnants museum"), ("buu dien", "central post office"),
        ("van mieu", "temple of literature"), ("lang bac", "ho chi minh mausoleum"), ("lang chu tich", "ho chi minh mausoleum"), ("hoang thanh", "imperial citadel"),
        ("dai noi", "imperial citadel imperial city"), ("chua mot cot", "one pillar pagoda"), ("nha tu hoa lo", "hoa lo prison"), ("bao tang dan toc", "museum of ethnology"),
        ("cho ben thanh", "ben thanh market"), ("dia dao cu chi", "cu chi tunnels"), ("chua thien mu", "thien mu pagoda"), ("lang khai dinh", "tomb of khai dinh"),
        ("lang tu duc", "tomb of tu duc"), ("lang minh mang", "tomb of minh mang"), ("chua cau", "japanese covered bridge"), ("thanh dia my son", "my son sanctuary"),
        ("ngu hanh son", "marble mountains"), ("bao tang cham", "cham museum"), ("thap ba", "po nagar"), ("nui fansipan", "fansipan cable car"), ("nha hat lon", "opera house"),
    };
    // Tên tiếng Việt đúng dấu của các mục Wikivoyage ghi bằng tiếng Anh
    private static readonly (string En, string Ten)[] TenVietTheoAnh =
    {
        ("independence palace", "Dinh Độc Lập"), ("reunification palace", "Dinh Độc Lập"), ("notre dame cathedral", "Nhà thờ Đức Bà"), ("war remnants museum", "Bảo tàng Chứng tích Chiến tranh"),
        ("central post office", "Bưu điện Trung tâm"), ("temple of literature", "Văn Miếu"), ("ho chi minh mausoleum", "Lăng Bác"), ("imperial citadel", "Hoàng thành"), ("imperial city", "Đại Nội"),
        ("one pillar pagoda", "Chùa Một Cột"), ("hoa lo prison", "Nhà tù Hỏa Lò"), ("museum of ethnology", "Bảo tàng Dân tộc học"), ("ben thanh market", "Chợ Bến Thành"), ("cu chi tunnels", "Địa đạo Củ Chi"),
        ("thien mu pagoda", "Chùa Thiên Mụ"), ("japanese covered bridge", "Chùa Cầu"), ("my son sanctuary", "Thánh địa Mỹ Sơn"), ("marble mountains", "Ngũ Hành Sơn"), ("cham museum", "Bảo tàng Chăm"), ("opera house", "Nhà hát lớn"),
        ("perfume pagoda", "Chùa Hương"), ("dragon bridge", "Cầu Rồng"), ("golden bridge", "Cầu Vàng"),
    };

    private static (string Ten, string Khoa)? TenViet(string ten)
    {
        var n = TextUtil.Normalize(ten);
        // Nhà hát Opera ở nước ngoài, nhà thờ Đức Bà Paris có tên riêng trong dữ liệu: chỉ đổi khi tên gần như trùng hẳn
        foreach (var (en, vi) in TenVietTheoAnh)
            if (TextUtil.HasPhrase(n, en) && n.Trim().Length <= en.Length + 12) return (vi, TextUtil.Normalize(vi).Trim());
        return null;
    }

    private static readonly string[] AskHours = { "mo cua", "may gio", "gio mo", "dong cua", "gio giac", "gia ve", "ve vao", "ve bao nhieu", "mat phi", "mien phi" };
    private static readonly Dictionary<string, string> CoSoText = new()
    {
        ["an_uong"] = "nhà hàng, quán ăn", ["do_uong"] = "quán bar, cà phê", ["luu_tru"] = "khách sạn, nhà nghỉ", ["mua_sam"] = "mua sắm",
        ["hoat_dong"] = "hoạt động, tour, lặn biển, spa", ["tham_quan"] = "điểm tham quan khác", ["khac"] = "khác",
    };

    /// <summary>Cơ sở tham khảo Wikivoyage (bản 12/2026) theo ý định câu hỏi; giữ nguyên giá, giờ, điện thoại kèm ngày cập nhật.</summary>
    /// <summary>Tụ điểm giải trí người lớn trong Wikivoyage (phố đèn đỏ, bar go-go): không giới thiệu cho khách.</summary>
    private static readonly Regex AdultOnly = new(@"\b(?:brothels?|red[- ]light|a?go-?gos?|strip clubs?|adult fantasy|prostitut\w*)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Nhiều mục mất con số khi trích từ Wikivoyage, chỉ còn "From", "US": không phải giá
    private static readonly Regex CoGia = new(@"\d|\b(?:free|donations?|cheap|(?:in)?expensive|moderate|mid-range|budget|reasonabl[ey]|low prices|varies)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex UsdPrice = new(@"(?:USD|US\$|\$)\s?(\d{1,5})|(\d{1,5})\s?(?:USD|US\$|\$)", RegexOptions.Compiled);

    private static void AppendCoSo(StringBuilder sb, TravelSnapshot s, DiemDen d, Detected det, string norm, TimQuan.KhuHoi? khu = null, TimQuan.YeuCau? quan = null)
    {
        var trongKhu = khu is null ? [] : TimQuan.CoSoTrongKhu(s, khu).Select(x => x.Id).ToHashSet();
        var items = s.CoSos.Where(x => x.DiemDenId == d.Id && !AdultOnly.IsMatch(x.Ten + " " + x.MoTa)).ToList();
        // Khách hỏi riêng một món thì chỉ giữ quán có nhắc tới món đó: hỏi hải sản không đưa quán bò nướng
        if (quan?.TenMon is { } mon && TextUtil.Normalize(mon) is var monGon)
        {
            var tu = ViToEn.Where(v => TextUtil.HasPhrase(monGon, v.Key)).SelectMany(v => v.Value).Append(monGon.Trim()).ToList();
            items.RemoveAll(x => x.Loai is "an_uong" or "do_uong" && TextUtil.Normalize(x.Ten + " " + x.MoTa) is var chu && !tu.Any(t => chu.Contains(" " + t)));
        }
        if (items.Count == 0) return;
        var want = new Dictionary<string, int>();
        void Want(string loai, int n) => want[loai] = Math.Max(want.GetValueOrDefault(loai), n);
        var en = new List<string>();
        foreach (var (vi, loai, words) in CoSoKeywords)
            if (vi.Any(k => TextUtil.HasPhrase(norm, k))) { Want(loai, 8); en.AddRange(words); }
        foreach (var (vi, words) in ViToEn) if (TextUtil.HasPhrase(norm, vi)) en.AddRange(words);
        if (quan?.Loai == "ca_phe") Want("do_uong", 6);
        else if (det.Intents.Contains("an_uong")) { Want("an_uong", 6); Want("do_uong", 2); }
        if (det.Intents.Contains("luu_tru")) Want("luu_tru", 8);
        if (det.Intents.Contains("chi_phi")) { Want("luu_tru", 4); Want("an_uong", 4); }
        if (det.Intents.Contains("tham_quan")) { Want("hoat_dong", 4); Want("tham_quan", 3); }
        if (det.Intents.Contains("lich_trinh")) Want("hoat_dong", 3);
        if (det.Tags.Contains("mua_sam")) Want("mua_sam", 6);
        if (AskHours.Any(k => TextUtil.HasPhrase(norm, k))) Want("tham_quan", 8);

        // Khách không hỏi giá, giờ, liên hệ hay quán ăn, khách sạn: không đưa số liệu, tránh câu trả lời chen giá vé khách không hỏi
        var canSoLieu = want.Keys.Any(k => k is "an_uong" or "do_uong" or "luu_tru" or "mua_sam") || det.Intents.Contains("chi_phi") || AskHours.Any(k => TextUtil.HasPhrase(norm, k))
                        || HasAny(norm, "gia", "bao nhieu", "dien thoai", "lien he", "dia chi", "so dt", "sdt") || CoSoKeywords.Any(k => k.Vi.Any(v => TextUtil.HasPhrase(norm, v)));

        var terms = en.Select(w => w.ToLowerInvariant()).Distinct().ToList();
        // Mục được gọi đúng tên phải lên đầu: so cặp từ liền nhau của câu hỏi với tên mục, kèm tên tiếng Anh của địa danh quen thuộc
        var ask = norm + string.Concat(PlaceNamesEn.Where(p => TextUtil.HasPhrase(norm, p.Vi) || det.Places.Any(x => TextUtil.HasPhrase(TextUtil.Normalize(x.Ten), p.Vi))).Select(p => p.En + " "));
        var askWords = ask.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var pairs = askWords.Zip(askWords.Skip(1), (a, b) => a + " " + b).ToHashSet();
        var city = TextUtil.Normalize(d.Ten);
        int Named(CoSo x)
        {
            var w = TextUtil.Normalize(x.Ten).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return w.Zip(w.Skip(1), (a, b) => a + " " + b).Count(p => pairs.Contains(p) && !TextUtil.HasPhrase(city, p) && !CommonPairs.Contains(p));
        }
        double Score(CoSo x)
        {
            var text = (x.Ten + " " + x.MoTa).ToLowerInvariant();
            // Khách muốn tiết kiệm: không đưa khách sạn, nhà hàng đắt lên trước (giá thấp nhất ghi bằng USD trên 40)
            var dear = det.Khach.PriceLevel == 1 && x.Gia is not null && UsdPrice.Match(x.Gia) is { Success: true } p
                       && int.Parse(p.Groups[1].Success ? p.Groups[1].Value : p.Groups[2].Value) > 40 ? 15 : 0;
            return (trongKhu.Contains(x.Id) ? 50 : 0) + Named(x) * 20 - dear + terms.Count(t => text.Contains(t)) * 3 + (x.MoTa is null ? 0 : 1) + (x.Gia is null ? 0 : 0.5) + (x.GioMoCua is null ? 0 : 0.3);
        }
        // Khách gọi tên một cơ sở cụ thể ("khách sạn Majestic", "Independence Palace"): thêm nhóm chứa mục đó
        foreach (var x in items.Where(x => Named(x) > 0).Take(3)) { Want(x.Loai, 3); canSoLieu = true; }
        // Điểm tham quan đã có trong danh sách tiếng Việt thì không đưa lại bằng tên tiếng Anh ("Independence Palace" là Dinh Độc Lập)
        if (!canSoLieu)
            items.RemoveAll(x => x.Loai == "tham_quan" && TenViet(x.Ten) is { } vi && s.DiaDiems.Any(y => y.DiemDenId == d.Id && TextUtil.HasPhrase(TextUtil.Normalize(y.Ten), vi.Khoa)));
        if (want.Count == 0) { Want("an_uong", 3); Want("luu_tru", 3); Want("hoat_dong", 3); canSoLieu = HasAny(norm, "gia", "bao nhieu"); }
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
                if (d.PhamVi == "trong_nuoc" && TenViet(x.Ten) is { } tv) parts.Add($"gọi bằng tên tiếng Việt: {tv.Ten}");
                if (trongKhu.Contains(x.Id)) parts.Add($"ở {khu!.Noi.TenGoi}");
                if (x.KhuVuc is not null) parts.Add($"khu {x.KhuVuc}");
                if (x.DiaChi is not null) parts.Add($"địa chỉ: {x.DiaChi}");
                if (canSoLieu && x.GioMoCua is not null && CleanHours(x.GioMoCua) is { Length: > 0 } gio) parts.Add($"giờ: {gio}");
                if (canSoLieu && x.Gia is not null && CoGia.IsMatch(x.Gia)) parts.Add($"giá: {x.Gia}");
                if (canSoLieu && x.DienThoai is not null) parts.Add($"điện thoại: {x.DienThoai}");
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
        ("mùa nước đổ", new[] { "nước đổ", "mùa đổ nước", "nuoc do" }, new[] { "nước đổ", "đổ nước" }),
        ("hoa ban", new[] { "hoa ban" }, new[] { "hoa ban" }),
        ("hoa mận, hoa đào", new[] { "hoa mận", "hoa đào", "mận đào", "hoa man", "hoa dao" }, new[] { "hoa mận", "hoa đào", "mận", "đào nở" }),
        ("hoa cải", new[] { "hoa cải", "hoa cai" }, new[] { "hoa cải", "cải trắng" }),
        ("hoa sen", new[] { "hoa sen", "mùa sen", "sen nở", "mua sen" }, new[] { "sen nở", "mùa sen", "hoa sen" }),
        ("mùa trái cây", new[] { "trái cây", "vải thiều", "nhãn lồng", "trai cay", "mùa vải" }, new[] { "trái cây", "vải thiều", "mùa nhãn", "nhãn lồng" }),
        ("tuyết, băng giá", new[] { "tuyết", "băng giá", "ngắm tuyết", "tuyet", "bang gia" }, new[] { "tuyết", "băng giá" }),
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
                .Where(x => (det.Scope is null || x.D.PhamVi == det.Scope) && (det.Region is null || QuestionParser.InRegion(x.D, det.Region)) && (dests.Count == 0 || dests.Contains(x.D))).Take(12).ToList();
            if (rows.Count == 0 && dests.Count == 0 && det.Region is null && det.Scope is null) continue;   // để phần tìm theo nội dung trả lời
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
        if (det.Region is not null) cand = cand.Where(d => QuestionParser.InRegion(d, det.Region));
        if (det.Near is not null)
        {
            // Nơi lân cận: trong nước theo khoảng cách, nước ngoài theo cùng quốc gia
            cand = det.Near.PhamVi == "trong_nuoc"
                ? cand.Where(d => d.Id != det.Near.Id && QuestionParser.Km(s, det.Near.Id, d.Id) <= (det.Days >= 3 ? 260 : 130))
                : cand.Where(d => d.Id != det.Near.Id && d.QuocGia == det.Near.QuocGia);
        }
        if (det.Tags.Count > 0 && cand.Where(d => det.Tags.Any(t => d.LoaiHinh.Split(',').Contains(t))).ToList() is { Count: > 0 } tagged) cand = tagged;
        var list = cand.ToList();
        var where = det.Near is not null ? $" GẦN {det.Near.Ten.ToUpperInvariant()}" : det.Region is not null ? $" Ở {det.Region.Ten.ToUpperInvariant()}"
            : det.Scope is null ? "" : det.Scope == "nuoc_ngoai" ? " (nước ngoài)" : " (trong nước)";
        if (det.Region?.VungKhiHau is { } vk && s.VungKhiHaus.FirstOrDefault(v => v.Ten == vk) is { } kh)
            sb.AppendLine($"## KHÍ HẬU VÙNG {kh.Ten.ToUpperInvariant()}\n- {kh.KhiHau}. Thời điểm nên đi: {kh.ThoiDiem}.\n");
        if (det.Near is not null)
        {
            var ngoai = s.DiaDiems.Where(x => x.DiemDenId == det.Near.Id && x.NgoaiThanh && x.Gio <= 12).Take(8).ToList();
            if (ngoai.Count > 0)
            {
                shown.Add(det.Near.Id);
                sb.AppendLine($"## ĐỊA ĐIỂM NGOẠI THÀNH {det.Near.Ten.ToUpperInvariant()} (đi trong ngày)");
                foreach (var x in ngoai) sb.AppendLine($"- {x.Ten} [{LoaiText(x.Loai)}; khu vực {x.KhuVuc}; khoảng {x.Gio.ToString("0.#", Inv)} giờ]: {x.MoTa}" + (x.LuuY is null ? "" : $" Lưu ý: {x.LuuY}"));
                sb.AppendLine();
            }
        }

        string Distance(DiemDen d) => det.Near is not null && QuestionParser.Km(s, det.Near.Id, d.Id) is { } km ? $"cách {det.Near.Ten} khoảng {Math.Round(km / 5) * 5:0} km đường chim bay; " : "";
        // Chưa nói trong nước hay nước ngoài: phần lớn là trong nước, thêm vài nơi nước ngoài
        List<DiemDen> Pick(IEnumerable<DiemDen> src, int n)
        {
            var ranked = Rank(s, src, det).ToList();
            if (det.Scope is not null || det.Region is not null || det.Near is not null) return ranked.Take(n).ToList();
            var trong = ranked.Where(d => d.PhamVi == "trong_nuoc").Take(n - 2).ToList();
            return trong.Concat(ranked.Where(d => d.PhamVi != "trong_nuoc").Take(n - trong.Count)).ToList();
        }

        if (det.Months.Count > 0)
        {
            sb.AppendLine($"## GỢI Ý ĐIỂM ĐẾN{where} THEO THÁNG {string.Join(", ", det.Months)}");
            var good = list.Where(d => AvgLevel(s, d.Id, det.Months) >= 2.5).ToList();
            if (good.Count == 0 && list.Count > 0)
            {
                sb.AppendLine("- Không có nơi nào được đánh giá \"rất nên đi\" trong thời gian này; dưới đây là các nơi vẫn đi được, nói rõ điều này với khách.");
                good = list.Where(d => AvgLevel(s, d.Id, det.Months) >= 1.9).ToList();
            }
            if (good.Count == 0) sb.AppendLine("- Không có điểm đến nào trong dữ liệu được đánh giá rất phù hợp cho thời gian này với điều kiện đã nêu.");
            var top = Pick(good, 8);
            foreach (var d in top)
            {
                shown.Add(d.Id);
                sb.AppendLine($"- {d.Ten} ({Distance(d)}{d.QuocGia}; {string.Join(", ", d.LoaiHinh.Split(',').Select(TagText))}; {d.NgayTu} đến {d.NgayDen} ngày; chi phí {Vnd(d.ChiPhi)}): {d.MoTa} " +
                              string.Join("; ", det.Months.Select(m => MonthText(s, d.Id, m))) + "." + Foods(s, d, det));
            }
            var rest = Rank(s, good, det).Where(d => !top.Contains(d)).Take(20).Select(d => d.Ten).ToList();
            if (rest.Count > 0) sb.AppendLine("- Cũng rất phù hợp: " + string.Join(", ", rest) + ".");
            var bad = Rank(s, list.Where(d => AvgLevel(s, d.Id, det.Months) < 1.5 && Popular.Contains(d.Ma)), det, byMonth: false).Take(5)
                .Select(d => $"{d.Ten} ({s.Thangs.FirstOrDefault(t => t.DiemDenId == d.Id && det.Months.Contains(t.Thang) && t.GhiChu is not null)?.GhiChu ?? "thời tiết không thuận lợi"})").ToList();
            if (bad.Count > 0) sb.AppendLine("- Không khuyến khích trong thời gian này: " + string.Join("; ", bad) + ".");
        }
        else if (det.Tags.Count > 0 || det.Scope is not null || det.Region is not null || det.Near is not null || det.Khach.Companions.Count > 0 || det.Khach.Budget is not null || det.Khach.PriceLevel is not null && det.Intents.Count > 0)
        {
            sb.AppendLine($"## ĐIỂM ĐẾN PHÙ HỢP{where}" + (det.Tags.Count > 0 ? " (sở thích: " + string.Join(", ", det.Tags.Select(TagText)) + ")" : ""));
            if (list.Count == 0) sb.AppendLine("- Không có điểm đến nào trong dữ liệu khớp điều kiện đã nêu.");
            // Hỏi món ăn: ưu tiên điểm đến nổi tiếng ẩm thực để trải đủ vùng miền
            var top = Pick(det.Intents.Contains("an_uong") && list.Any(d => d.LoaiHinh.Contains("am_thuc")) && det.Region is null ? list.Where(d => d.LoaiHinh.Contains("am_thuc")) : list, 10);
            foreach (var d in top)
            {
                shown.Add(d.Id);
                var best = s.Thangs.Where(t => t.DiemDenId == d.Id && t.MucDo == 3).Select(t => t.Thang);
                sb.AppendLine($"- {d.Ten} ({Distance(d)}{d.QuocGia}): {d.MoTa} Số ngày gợi ý: {d.NgayTu} đến {d.NgayDen}. Tháng rất nên đi: {string.Join(", ", best)}. Chi phí tương đối: {Vnd(d.ChiPhi)}." + Foods(s, d, det));
            }
            var rest = Rank(s, list, det).Where(d => !top.Contains(d)).Take(20).Select(d => d.Ten).ToList();
            if (rest.Count > 0) sb.AppendLine("- Nơi khác cùng điều kiện: " + string.Join(", ", rest) + ".");
        }
        else
        {
            sb.AppendLine("## KẾT QUẢ TRA CỨU");
            sb.AppendLine("- Không nhận ra điểm đến, tháng hay sở thích cụ thể trong câu hỏi. Nếu mục ĐOẠN TÀI LIỆU LIÊN QUAN bên dưới có nội dung khách hỏi thì trả lời theo đó; " +
                          "nếu không thì hỏi lại điểm đến, thời gian, số ngày hoặc sở thích; nếu khách hỏi điểm đến không có trong danh sách bên dưới thì nói chưa có dữ liệu.");
        }
        sb.AppendLine();

        // Hỏi lịch trình cho cả vùng: đề xuất một tuyến qua các điểm chính của vùng
        if (det.Region is { Ma.Length: > 0 } && det.Intents.Contains("lich_trinh"))
        {
            var route = new List<DiemDen>();
            var budgetDays = det.Days ?? 4;
            foreach (var d in Rank(s, list.Where(d => det.Months.Count == 0 || AvgLevel(s, d.Id, det.Months) >= 2), det))
            {
                if (route.Count > 0 && (route.Sum(x => x.NgayTu) + d.NgayTu > budgetDays || route.Min(x => QuestionParser.Km(s, x.Id, d.Id) ?? 999) > 230)) continue;
                route.Add(d);
                if (route.Count == 3) break;
            }
            if (route.Count > 0) AppendTour(sb, s, route, det, "hệ thống đề xuất, khách có thể đổi");
        }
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

    private static string TagText(string t) => t switch
    {
        "bien" => "biển", "nui" => "núi", "thanh_pho" => "thành phố", "giai_tri" => "giải trí", "check_in" => "check-in", _ => LoaiText(t),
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
    private const double EveningCapacity = 3.0;

    /// <summary>buaAn: viết thêm dòng bữa ăn dưới mỗi ngày, theo các nơi của ngày đó (buổi, địa điểm).</summary>
    public static List<string> Build(IReadOnlyList<DiaDiem> places, int days, double DayCapacity = 7.0, Func<IReadOnlyList<(string Buoi, DiaDiem X)>, string>? buaAn = null)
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
        // Điểm ngắn ở rất xa (ví dụ 1,5 giờ tham quan cách 115 km): chỉ xếp khi đã hết điểm gần
        pool = pool.OrderBy(p => Far(p) && p.UuTien >= 2 ? 1 : 0).ToList();
        // Chuyến 1-2 ngày: bỏ hẳn điểm phụ ở xa (từ 45 km) nếu các điểm gần đã đủ dùng, chỉ nêu ở phần chưa xếp
        var minor = pool.Where(p => days <= 2 && p.UuTien == 3 && p.NgoaiThanh && KmRx.Match(p.KhuVuc) is { Success: true } m && int.Parse(m.Groups[1].Value) >= 45).ToList();
        if (pool.Except(minor).Where(p => p.Buoi != "toi").Sum(p => p.Gio) >= 3.5 * days) pool = pool.Except(minor).ToList(); else minor = [];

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
            // Ngày cuối: điểm ưu tiên 1 ở khu khác trong trung tâm phải vào lịch trước điểm phụ cùng khu
            if (i == normalDays - 1 && !seed.NgoaiThanh)
                foreach (var p in pool.Where(p => p.UuTien == 1 && !p.NgoaiThanh).ToList()) if (Fits(p)) Take(p);
            foreach (var p in pool.Where(p => p.KhuVuc == seed.KhuVuc).ToList()) if (FitsSameArea(p)) Take(p);
            // Điểm xa trung tâm chỉ ghép với điểm cùng khu vực, không ghép vào ngày ở khu khác
            foreach (var p in pool.Where(p => p.UuTien <= 2 && !p.NgoaiThanh && !seed.NgoaiThanh).ToList()) if (Fits(p)) Take(p);
            // Ngày cuối lấp chỗ trống: trước hết điểm gần trung tâm hoặc cùng khu vực, còn chỗ mới thêm điểm xa
            if (i == normalDays - 1)
            {
                foreach (var p in pool.Where(p => !p.NgoaiThanh && !Far(seed) || p.KhuVuc == seed.KhuVuc).ToList()) if (Fits(p)) Take(p);
                // Điểm xa: chỉ thêm các điểm cùng một khu vực, không chạy nhiều hướng trong một ngày
                string? farArea = seed.NgoaiThanh ? seed.KhuVuc : null;
                foreach (var p in pool.ToList())
                {
                    if (p.NgoaiThanh && farArea is not null && p.KhuVuc != farArea || (Far(p) || Far(seed)) && Area(p.KhuVuc) != Area(seed.KhuVuc)) continue;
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
                                           && (roots.Contains(Area(p.KhuVuc)) || !otherArea && !Far(p) && !day.Any(Far)))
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
            var noi = new List<(string, DiaDiem)>();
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
                noi.Add((slot, p));
            }
            // Ghi rõ buổi trống để mô hình không bỏ lửng (lần chạy v1.8.3: Tokyo ngày 1 không có buổi chiều)
            if (!parts.Any(x => x.StartsWith("Cả ngày")))
            {
                if (!parts.Any(x => x.StartsWith("Sáng"))) parts.Insert(0, "Sáng: tự do");
                if (!parts.Any(x => x.StartsWith("Chiều"))) parts.Insert(parts.FindLastIndex(x => x.StartsWith("Sáng")) + 1, "Chiều: tự do");
            }
            lines.Add($"- Ngày {n} ({title}; khu vực {areas}): " + string.Join("; ", parts));
            if (buaAn is not null) lines.Add(buaAn(noi));
            n++;
        }
        for (; n <= days; n++)
        {
            lines.Add($"- Ngày {n}: thời gian tự do, nghỉ ngơi, ăn uống, mua sắm hoặc quay lại điểm yêu thích.");
            if (buaAn is not null) lines.Add(buaAn([]));
        }
        var left = pool.Concat(minor).Concat(dayTrips.Except(chosenTrips)).Concat(fullDay.Except(fullDaysUsed)).ToList();
        if (left.Count > 0) lines.Add("- Chưa xếp vào lịch (có thể thay thế nếu thêm ngày): " + string.Join(", ", left.Select(p => p.Ten)));
        if (multiDay.Count > 0) lines.Add("- Chuyến nhiều ngày, đi riêng (không nằm trong lịch trên): " + string.Join(", ", multiDay.Select(p => p.Ten)));
        return lines;
    }

    // "Vĩnh Linh (ven biển, ...)" và "Vĩnh Linh – Gio Linh (...)" cùng vùng "Vĩnh Linh"
    private static string Area(string khuVuc) => Regex.Split(khuVuc, @"\s*[(,–]|\s-\s")[0].Trim();

    private static readonly Regex KmRx = new(@"khoảng (\d+) km", RegexOptions.Compiled);
    /// <summary>Cách trung tâm từ 60 km: không ghép chung ngày với khu vực khác.</summary>
    private static bool Far(DiaDiem p) => p.NgoaiThanh && KmRx.Match(p.KhuVuc) is { Success: true } m && int.Parse(m.Groups[1].Value) >= 60;

    private static int Order(string buoi) => buoi switch { "ca_ngay" => 0, "sang" => 1, "bat_ky" => 2, "chieu" => 3, _ => 4 };
}
