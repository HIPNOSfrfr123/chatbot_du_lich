using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Đọc các chi tiết trong câu hỏi: tháng, số ngày, ngân sách, người đi cùng, vùng miền, tên địa điểm cụ thể, nơi xuất phát.
/// Toàn hàm thuần, không gọi LLM, nên kiểm thử được từng câu (SelfTest.ParserTests).
/// </summary>
public static class QuestionParser
{
    public const int MaxDays = 14;

    /// <summary>Chữ thường, bỏ dấu nhưng giữ dấu câu ("tháng 6-8", "3, 4", "2/9").</summary>
    private static string Bare(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"\s+", " ");
    }

    // ---------- Tháng ----------
    private const string Unit = @"(?! ?(?:ngay|dem|nguoi|trieu|tr\b|tuan|k\b|nghin|ngan|n\d|lan|noi|dia diem|diem|mon))";
    private static readonly Regex MonthRange = new(@"\bthang ?(\d{1,2}) ?(?:-|–|den|toi) ?(?:thang ?)?(\d{1,2})\b" + Unit, RegexOptions.Compiled);
    private static readonly Regex MonthList = new(@"\bthang ?(\d{1,2})\b((?: ?(?:,|/|va|hoac|hay) ?(?:thang ?)?\d{1,2}\b" + Unit + ")*)", RegexOptions.Compiled);
    private static readonly Regex MonthShort = new(@"(?<![\w/])t(8|9|1[0-2])(?!\w)", RegexOptions.Compiled);
    private static readonly Regex DayMonth = new(@"(?<![\d/.,])(\d{1,2})/(\d{1,2})(?![\d]|/\d{1,2}/)" + Unit, RegexOptions.Compiled);
    private static readonly Regex MonthsLater = new(@"\b(\d{1,2}|mot|hai|ba) thang nua\b", RegexOptions.Compiled);

    // Tháng viết bằng chữ: từ đứng sau "tháng" phải đúng dấu ("sáu", không phải "sau") hoặc không có dấu và không gây nhầm
    private static readonly (string Word, int Month, bool BareOk)[] MonthWords =
    {
        ("mười hai", 12, true), ("mười một", 11, true), ("giêng", 1, true), ("chạp", 12, true), ("một", 1, true), ("hai", 2, true), ("ba", 3, true),
        ("tư", 4, true), ("bốn", 4, true), ("năm", 5, true), ("sáu", 6, false), ("bảy", 7, true), ("bẩy", 7, true), ("tám", 8, true),
        ("chín", 9, true), ("mười", 10, true),
    };

    public static List<int> Months(string question, DateTime now)
    {
        var months = new List<int>();
        void Add(params int[] ms) { foreach (var x in ms) if (x is >= 1 and <= 12 && !months.Contains(x)) months.Add(x); }
        var bare = Bare(question);
        foreach (Match m in MonthRange.Matches(bare))
        {
            int a = int.Parse(m.Groups[1].Value), b = int.Parse(m.Groups[2].Value);
            if (a is < 1 or > 12 || b is < 1 or > 12) continue;
            for (var x = a; ; x = x % 12 + 1) { Add(x); if (x == b) break; }
        }
        foreach (Match m in MonthList.Matches(bare))
        {
            Add(int.Parse(m.Groups[1].Value));
            foreach (Match n in Regex.Matches(m.Groups[2].Value, @"\d+")) Add(int.Parse(n.Value));
        }
        foreach (Match m in MonthShort.Matches(bare)) Add(int.Parse(m.Groups[1].Value));
        foreach (Match m in DayMonth.Matches(bare))
            if (int.Parse(m.Groups[1].Value) is >= 1 and <= 31) Add(int.Parse(m.Groups[2].Value));
        foreach (Match m in MonthsLater.Matches(bare))
            Add((now.Month - 1 + (m.Groups[1].Value switch { "mot" => 1, "hai" => 2, "ba" => 3, var d => int.Parse(d) })) % 12 + 1);

        var tokens = TextUtil.SurfaceTokens(question);
        for (var i = 0; i + 1 < tokens.Length; i++)
        {
            if (TextUtil.Normalize(tokens[i]).Trim() != "thang") continue;
            foreach (var (word, month, bareOk) in MonthWords)
                if (Matches(tokens, i + 1, TextUtil.SurfaceTokens(word), bareOk)) { Add(month); break; }
        }

        var norm = TextUtil.Normalize(question);
        bool Has(params string[] ps) => ps.Any(p => TextUtil.HasPhrase(norm, p));
        if (Has("mua he", "mua ha", "nghi he", "he nay", "he nam nay", "he nam sau", "dip he")) Add(6, 7, 8);
        if (Has("mua thu")) Add(9, 10, 11);
        if (Has("mua dong")) Add(12, 1, 2);
        if (Has("mua xuan", "dau xuan")) Add(2, 3, 4);
        if (Has("dau nam") && !Has("dau nam hoc")) Add(1, 2);
        if (Has("cuoi nam")) Add(11, 12);
        if (Has("noel", "giang sinh", "christmas")) Add(12);
        if (Has("trung thu")) Add(9);
        if (Has("quoc khanh")) Add(9);
        if (Has("tet duong lich", "tet duong", "tet tay", "nam moi duong lich")) Add(1);
        else if (Has("tet") && !Has("tet trung thu", "tet doan ngo")) Add(1, 2);
        if (Has("thang nay", "cuoi tuan nay", "tuan nay", "hom nay", "ngay mai")) Add(now.Month);
        if (Has("tuan sau", "tuan toi", "cuoi tuan sau")) Add(now.AddDays(7).Month);
        if (Has("thang toi") || tokens.Zip(tokens.Skip(1)).Any(p => TextUtil.Normalize(p.First).Trim() == "thang"
                && (p.Second == "sau" && !Has("thang sau den", "thang sau bay")))) Add(now.Month % 12 + 1);
        return months;
    }

    private static bool Matches(string[] tokens, int at, string[] form, bool bareOk) =>
        at + form.Length <= tokens.Length && Enumerable.Range(0, form.Length).All(k =>
            TextUtil.SameAccents(tokens[at + k], form[k])
            || bareOk && TextUtil.IsBare(tokens[at + k]) && TextUtil.Normalize(tokens[at + k]) == TextUtil.Normalize(form[k]));

    // ---------- Số ngày ----------
    private static readonly Regex DaysNum = new(@" (\d{1,2}) ?(?:ngay|n ?\d{1,2} ?d) ", RegexOptions.Compiled);
    private static readonly Regex NightsNum = new(@" (\d{1,2}) ?dem ", RegexOptions.Compiled);
    private static readonly Regex WeeksNum = new(@" (\d|mot|hai) tuan ", RegexOptions.Compiled);
    private static readonly (string Word, int Days, bool BareOk)[] DayWords =
    {
        ("một ngày", 1, true), ("hai ngày", 2, true), ("ba ngày", 3, true), ("bốn ngày", 4, true), ("năm ngày", 5, false), ("sáu ngày", 6, false),
        ("bảy ngày", 7, false), ("tám ngày", 8, true), ("chín ngày", 9, true), ("mười ngày", 10, true),
    };

    /// <summary>Số ngày khách nói tới, chưa giới hạn (hàm gọi tự giới hạn theo MaxDays).</summary>
    public static int? Days(string question)
    {
        var norm = TextUtil.Normalize(question);
        var m = DaysNum.Match(norm);
        if (m.Success && int.Parse(m.Groups[1].Value) is > 0 and var d) return d;
        m = WeeksNum.Match(norm);
        if (m.Success && !norm.Contains(" mot tuan nua ")) return 7 * (m.Groups[1].Value switch { "mot" => 1, "hai" => 2, "0" => 1, var w => int.Parse(w) });
        if (TextUtil.HasPhrase(norm, "nua thang")) return 14;
        var tokens = TextUtil.SurfaceTokens(question);
        for (var i = 0; i + 1 < tokens.Length; i++)
            foreach (var (word, days, bareOk) in DayWords)
                if (Matches(tokens, i, TextUtil.SurfaceTokens(word), bareOk) && !(i + 2 < tokens.Length && TextUtil.Normalize(tokens[i + 2]).Trim() is "nao" or "kia"))
                    return days;
        m = NightsNum.Match(norm);
        if (m.Success && int.Parse(m.Groups[1].Value) is > 0 and var n) return n + 1;
        if (TextUtil.HasPhrase(norm, "cuoi tuan")) return 2;
        if (TextUtil.HasPhrase(norm, "trong ngay") || TextUtil.HasPhrase(norm, "di ve trong ngay")) return 1;
        return null;
    }

    // ---------- Ngân sách ----------
    private static readonly string[] BudgetWords = { "ngan sach", "kinh phi", "budget", "chi phi du kien", "co khoang", "trong tam", "tam", "toi da", "khong qua", "duoi",
        "du kien", "minh co", "em co", "voi", "chi co", "khoang", "tien" };
    private static readonly Regex Money = new(@"(?<![\d.,/])(\d+(?:[.,]\d+)*) ?(trieu|tr|cu|chai|nghin|ngan|k|dong|vnd|d)(?: ?(\d{1,3}|ruoi))?(?![a-z\d])", RegexOptions.Compiled);

    /// <summary>Ngân sách khách nêu (VNĐ). Chỉ nhận số tiền đi kèm từ nói về ngân sách, không nhận câu hỏi giá ("vé 500k đúng không").</summary>
    public static long? Budget(string question)
    {
        var bare = Bare(question);
        var norm = TextUtil.Normalize(question);
        if (!(BudgetWords.Any(w => TextUtil.HasPhrase(norm, w)) || Regex.IsMatch(norm, @" co \d+ ?(?:trieu|tr|cu)\b")) || Regex.IsMatch(norm, @" (?:gia|ve|phong)(?: \w+){0,4} (?:la|co phai|dung khong|bao nhieu) ")) return null;
        foreach (Match m in Money.Matches(bare))
            if (ToVnd(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value) is >= 100_000 and <= 1_000_000_000 and var v) return v;
        return null;
    }

    internal static long ToVnd(string number, string unit, string tail = "")
    {
        var scale = unit switch { "trieu" or "tr" or "cu" or "chai" => 1_000_000m, "nghin" or "ngan" or "k" => 1_000m, _ => 1m };
        decimal v;
        if (scale > 1 && Regex.IsMatch(number, @"^\d+[.,]\d{1,2}$")) v = decimal.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture);
        else if (!decimal.TryParse(Regex.Replace(number, "[.,]", ""), NumberStyles.None, CultureInfo.InvariantCulture, out v)) return 0;
        v = Math.Min(v, 1_000_000_000_000m) * scale;
        if (tail == "ruoi") v += scale / 2;
        else if (tail.Length > 0 && scale == 1_000_000m) v += int.Parse(tail) * (tail.Length switch { 1 => 100_000m, 2 => 10_000m, _ => 1_000m });
        return (long)Math.Min(v, long.MaxValue / 2m);
    }

    public static string VndText(long v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.') + "đ";

    /// <summary>"5 triệu (5.000.000đ)": ghi cả hai cách để lớp kiểm tra số liệu chấp nhận khi chatbot nhắc lại ngân sách.</summary>
    public static string BudgetText(long v) => (v >= 1_000_000 && v % 100_000 == 0
        ? (v / 1_000_000m).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " triệu" : v / 1000 + " nghìn") + $" ({VndText(v)})";

    // ---------- Người đi cùng ----------
    private static readonly (string Label, string[] Ask, string[] Fit)[] CompanionDefs =
    {
        ("gia đình có trẻ nhỏ", new[] { "trẻ nhỏ", "trẻ em", "con nhỏ", "em bé", "cho bé", "các bé", "có bé", "hai bé", "đưa con", "cho con", "tre nho", "tre em", "con nho", "em be" }, new[] { "gia đình" }),
        ("người lớn tuổi", new[] { "người già", "người lớn tuổi", "người cao tuổi", "ông bà", "bố mẹ", "ba mẹ", "cha mẹ", "nguoi gia", "nguoi lon tuoi", "ong ba", "bo me", "ba me" }, new[] { "gia đình", "mọi đối tượng" }),
        ("cặp đôi", new[] { "cặp đôi", "người yêu", "vợ chồng", "trăng mật", "hẹn hò", "bạn gái", "bạn trai", "cap doi", "nguoi yeu", "vo chong", "trang mat" }, new[] { "cặp đôi" }),
        ("nhóm bạn", new[] { "nhóm bạn", "bạn bè", "hội bạn", "lớp mình", "nhom ban", "ban be", "hoi ban" }, new[] { "nhóm bạn" }),
        ("gia đình", new[] { "gia đình", "cả nhà", "gia dinh", "ca nha" }, new[] { "gia đình" }),
        ("đi một mình", new[] { "một mình", "solo", "mot minh" }, new[] { "đi một mình" }),
    };

    public static List<string> Companions(string question)
    {
        var q = Surface(question);
        var found = CompanionDefs.Where(c => c.Ask.Any(a => q.Contains(" " + a + " ", StringComparison.Ordinal))).Select(c => c.Label).ToList();
        if (found.Contains("gia đình có trẻ nhỏ")) found.Remove("gia đình");
        return found;
    }

    public static IEnumerable<string> CompanionFit(string label) => CompanionDefs.First(c => c.Label == label).Fit;

    /// <summary>Các từ của câu, còn dấu, cách nhau một khoảng trắng (thêm khoảng trắng hai đầu).</summary>
    public static string Surface(string question) =>
        " " + string.Join(' ', TextUtil.SurfaceTokens(question)).Normalize(NormalizationForm.FormC) + " ";

    private static readonly Regex PeopleRx = new(@" (\d{1,2}|hai|ba|bon|nam|sau) (?:nguoi|ban|dua|ng) ", RegexOptions.Compiled);
    public static int? People(string question)
    {
        var m = PeopleRx.Match(TextUtil.Normalize(question));
        if (!m.Success) return null;
        return m.Groups[1].Value switch { "hai" => 2, "ba" => 3, "bon" => 4, "nam" => 5, "sau" => 6, var d => int.Parse(d) is > 0 and var n ? n : null };
    }

    // ---------- Vùng miền ----------
    /// <summary>Ma: các điểm đến của vùng, xếp theo tuyến đi thuận đường. VungKhiHau: tên dòng khí hậu trong bảng vung_khi_hau.</summary>
    public sealed record Region(string Ten, string[] Ask, string[] Ma, string[] VungNuocNgoai, string? VungKhiHau = null);

    private static string[] L(string s) => s.Split(' ');
    public static readonly Region[] Regions =
    {
        new("Tây Bắc", ["tay bac", "mien tay bac", "vung tay bac"], L("sa_pa moc_chau yen_bai mai_chau dien_bien_phu lai_chau"), [], "Trung du, miền núi phía Bắc"),
        new("Đông Bắc", ["dong bac", "vung dong bac"], L("ha_giang cao_bang ha_long bac_kan lang_son co_to tuyen_quang thai_nguyen bac_giang phu_tho"), [], "Trung du, miền núi phía Bắc"),
        new("Trung du và miền núi phía Bắc", ["mien nui phia bac", "trung du", "vung cao phia bac", "vung nui phia bac"],
            L("sa_pa ha_giang moc_chau cao_bang yen_bai mai_chau dien_bien_phu lai_chau bac_kan lang_son tuyen_quang thai_nguyen phu_tho tam_dao bac_giang"), [], "Trung du, miền núi phía Bắc"),
        new("Đồng bằng sông Hồng", ["dong bang song hong", "dong bang bac bo", "chau tho song hong"],
            L("ha_noi ninh_binh ha_long hai_phong cat_ba co_to bac_ninh nam_dinh ha_nam hai_duong hung_yen thai_binh"), [], "Đồng bằng sông Hồng, Quảng Ninh"),
        new("Bắc Trung Bộ", ["bac trung bo", "bac mien trung"], L("hue phong_nha thanh_hoa pu_luong sam_son nghe_an ha_tinh quang_tri lang_co"), [], "Bắc Trung Bộ"),
        new("Nam Trung Bộ", ["nam trung bo", "duyen hai nam trung bo", "nam mien trung", "duyen hai mien trung"],
            L("da_nang hoi_an quy_nhon phu_yen nha_trang mui_ne quang_ngai ly_son phan_rang"), [], "Nam Trung Bộ"),
        new("Tây Nguyên", ["tay nguyen", "cao nguyen mien trung"], L("da_lat buon_ma_thuot gia_lai kon_tum mang_den dak_nong"), [], "Tây Nguyên, cao nguyên Lâm Đồng"),
        new("Đông Nam Bộ", ["dong nam bo"], L("tp_hcm vung_tau con_dao tay_ninh cat_tien dong_nai binh_duong binh_phuoc"), [], "Đông Nam Bộ"),
        new("Miền Tây (Đồng bằng sông Cửu Long)", ["mien tay", "dong bang song cuu long", "tay nam bo", "song nuoc mien tay", "mekong", "me kong"],
            L("can_tho chau_doc my_tho ben_tre phu_quoc soc_trang ca_mau dong_thap vinh_long tra_vinh ha_tien rach_gia nam_du bac_lieu long_an hau_giang"), [], "Đồng bằng sông Cửu Long"),
        new("Miền Bắc", ["mien bac", "phia bac", "ngoai bac"],
            L("ha_noi sa_pa ha_long ninh_binh ha_giang moc_chau hai_phong cat_ba cao_bang mai_chau tam_dao co_to yen_bai dien_bien_phu lai_chau bac_kan lang_son phu_tho thai_nguyen tuyen_quang bac_giang bac_ninh nam_dinh ha_nam hai_duong hung_yen thai_binh"), []),
        new("Miền Trung", ["mien trung"],
            L("da_nang hoi_an hue nha_trang quy_nhon phong_nha phu_yen ly_son phan_rang lang_co thanh_hoa sam_son pu_luong nghe_an ha_tinh quang_tri quang_ngai mui_ne"), []),
        new("Miền Nam", ["mien nam", "phia nam", "nam bo"],
            L("tp_hcm phu_quoc vung_tau con_dao can_tho chau_doc ben_tre my_tho tay_ninh cat_tien ca_mau soc_trang dong_thap vinh_long ha_tien rach_gia nam_du dong_nai binh_duong binh_phuoc long_an tra_vinh hau_giang bac_lieu"), []),
        new("Đông Nam Á", ["dong nam a"], [], ["Đông Nam Á"]),
        new("Đông Á", ["dong a", "dong bac a"], [], ["Đông Á"]),
        new("Nam Á", ["nam a"], [], ["Nam Á"]),
        new("Trung Đông", ["trung dong"], [], ["Trung Đông"]),
        new("Châu Á", ["chau a"], [], ["Đông Á", "Đông Nam Á", "Nam Á", "Trung Đông"]),
        new("Châu Âu", ["chau au"], [], ["Châu Âu"]),
        new("Châu Mỹ", ["chau my", "bac my", "nam my"], [], ["Bắc Mỹ", "Nam Mỹ"]),
        new("Châu Phi", ["chau phi"], [], ["Châu Phi"]),
        new("Châu Đại Dương", ["chau dai duong", "chau uc"], [], ["Châu Đại Dương"]),
    };

    // Cụm dài trước ("miền Tây Bắc" trước "miền Tây", "Đông Nam Bộ" trước "Nam Bộ", "Đông Nam Á" trước "Nam Á")
    private static readonly (string Phrase, Region R)[] RegionPhrases =
        Regions.SelectMany(r => r.Ask.Select(a => (a, r))).OrderByDescending(x => x.a.Length).ToArray();

    public static Region? FindRegion(string question)
    {
        var norm = TextUtil.Normalize(question);
        // Không phải tên vùng: "miền Tây Nghệ An", "Thái Bình Dương"... và "phía Bắc đảo", "đi đông á" gõ không dấu đã có dạng riêng
        norm = Regex.Replace(norm, @" mien tay (?:nghe an|nuoc my)(?= )", " ");
        foreach (var (phrase, r) in RegionPhrases) if (TextUtil.HasPhrase(norm, phrase)) return r;
        return null;
    }

    public static bool InRegion(DiemDen d, Region r) => r.Ma.Contains(d.Ma) || r.VungNuocNgoai.Contains(d.Vung);

    // ---------- Địa điểm cụ thể trong câu hỏi ----------
    private static readonly object PlaceLock = new();
    private static TravelSnapshot? _placesOf;
    private static Dictionary<string, List<(DiaDiem P, string[] Form, bool Full)>> _places = [];

    private static readonly string[] DropPrefixes = { "khu tam linh ", "vuon quoc gia ", "thang canh ", "khu du lich sinh thai ", "khu du lich ", "khu di tich ", "di tich ", "khu bao ton ",
        "bai bien ", "bien ", "ho ", "nui ", "dinh ", "dao ", "deo ", "thac ", "dong ", "cao nguyen ", "dam ", "ban " };

    // Tên quá chung, không đủ để biết khách hỏi nơi nào
    private static readonly HashSet<string> GenericPlaces = new()
    {
        "cho dem", "cho noi", "pho co", "pho di bo", "trai tim", "thien duong", "vuon nho", "cong chieng", "doi phat", "rung reu", "lo ruou", "central market",
        "national museum", "national gallery", "royal palace", "city palace", "west lake", "bell tower", "clock tower", "grand mosque", "sunset beach", "sunrise beach",
        "white beach", "blue lagoon", "nha hat thanh pho", "cho trung tam", "bao tang tinh", "quang truong", "thanh co", "pho tay", "pho cafe", "nha tho lon", "cap treo",
    };
    // Trùng từ thường khi gõ không dấu ("tau tre", "den do"): phải viết đúng dấu mới nhận
    private static readonly HashSet<string> RiskyBare = new()
    {
        "con den", "tau tre", "am tien", "dau tieng", "mat than", "long coc", "xuan thanh", "den do", "den con", "den bo", "xuan huong", "van mieu", "bai sau", "ngoc chien",
        "co cung", "lang diem", "lang nom", "dong cao", "bien ho", "ban don", "tu thuc", "dao hoa", "dong hoi", "nui voi", "suoi voi", "my lai", "can gio",
    };

    private static Dictionary<string, List<(DiaDiem P, string[] Form, bool Full)>> PlaceIndex(TravelSnapshot s)
    {
        lock (PlaceLock)
        {
            if (ReferenceEquals(_placesOf, s)) return _places;
            var index = new Dictionary<string, List<(DiaDiem, string[], bool)>>();
            // "Hồ Hòa Bình" bỏ chữ "Hồ" thành tên tỉnh: để phần nhận diện điểm đến lo, không tính là tên địa điểm
            var destNames = s.TenGois.Select(t => t.CachGoi).Concat(s.DiemDens.Select(d => d.Ten)).Select(n => TextUtil.Normalize(n).Trim()).ToHashSet();
            foreach (var p in s.DiaDiems)
            {
                var m = Regex.Match(p.Ten, @"^(.*?)\s*\((.*)\)\s*(.*)$");
                var names = new List<string> { m.Success ? m.Groups[1].Value : p.Ten };
                if (m.Success) names.AddRange(m.Groups[2].Value.Split(','));
                // "Đảo Quan Lạn, Minh Châu", "Vũng Chùa – Đảo Yến", "Nhà thờ Đức Bà và Bưu điện Thành phố": nhận cả tên đầy đủ và từng phần
                names.AddRange(names.ToList().SelectMany(n => Regex.Split(n, @",\s*|\s+[–-]\s+|\s+và\s+")));
                foreach (var name in names.Distinct())
                {
                    var key = TextUtil.Normalize(name).Trim();
                    var form = TextUtil.SurfaceTokens(name);
                    Put(key, form, true);
                    foreach (var pre in DropPrefixes)
                        if (key.StartsWith(pre)) { Put(key[pre.Length..], form[pre.Trim().Split(' ').Length..], false); break; }
                }
                void Put(string key, string[] form, bool full)
                {
                    if (!full && destNames.Contains(key) || !key.Contains(' ') || key.Length < 4 || key.Split(' ').Length != form.Length) return;
                    if (!index.TryGetValue(key, out var list)) index[key] = list = [];
                    if (list.All(x => x.Item1.Id != p.Id)) list.Add((p, form, full));
                }
            }
            _places = index; _placesOf = s;
            return index;
        }
    }

    public sealed record PlaceHit(int Start, int Length, List<DiaDiem> Places);

    /// <summary>Tên địa điểm tham quan có trong câu hỏi (cụm dài nhất trước), so cả dấu. Một tên có thể ở nhiều tỉnh ("Chùa Hang").</summary>
    public static List<PlaceHit> Places(TravelSnapshot s, string question)
    {
        var index = PlaceIndex(s);
        var surface = TextUtil.SurfaceTokens(question);
        var norm = TextUtil.Normalize(question).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hits = new List<PlaceHit>();
        if (norm.Length != surface.Length) return hits;
        var allBare = surface.All(TextUtil.IsBare);
        for (var i = 0; i < norm.Length; i++)
            for (var n = Math.Min(9, norm.Length - i); n >= 2; n--)
            {
                var key = string.Join(' ', norm, i, n);
                if (!index.TryGetValue(key, out var list)) continue;
                var ok = list.Where(x => Enumerable.Range(0, n).All(k => TextUtil.SameAccents(surface[i + k], x.Form[k]))
                                         // Gõ không dấu: nhận tên từ 3 từ, hoặc tên đầy đủ 2 từ khi cả câu không dấu
                                         || (n >= 3 || x.Full && allBare) && !RiskyBare.Contains(key)
                                            && Enumerable.Range(0, n).All(k => TextUtil.SameAccents(surface[i + k], x.Form[k]) || TextUtil.IsBare(surface[i + k])))
                    .Select(x => x.P).ToList();
                if (ok.Count == 0 || GenericPlaces.Contains(key)) continue;
                hits.Add(new PlaceHit(i, n, ok));
                i += n - 1;
                break;
            }
        return hits;
    }

    /// <summary>Khoảng cách đường chim bay giữa hai điểm đến (km), null nếu thiếu tọa độ.</summary>
    public static double? Km(TravelSnapshot s, int a, int b)
    {
        if (!s.ToaDo.TryGetValue(a, out var x) || !s.ToaDo.TryGetValue(b, out var y)) return null;
        static double Rad(double d) => d * Math.PI / 180;
        var h = Math.Pow(Math.Sin(Rad(y.Lat - x.Lat) / 2), 2) + Math.Cos(Rad(x.Lat)) * Math.Cos(Rad(y.Lat)) * Math.Pow(Math.Sin(Rad(y.Lon - x.Lon) / 2), 2);
        return 2 * 6371 * Math.Asin(Math.Sqrt(h));
    }
}
