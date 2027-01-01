using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// "Loanh quanh Hà Đông có quán ăn nào": liệt kê quán quanh quận, phường, đường, khu đô thị, chợ, hồ... mà khách hỏi.
/// Dữ liệu là bảng quan_an, khu_vuc lấy từ OpenStreetMap, chỉ có tên, địa chỉ và tọa độ (không có giá, giờ mở cửa, đánh giá).
/// Danh sách do code soạn từ dữ liệu, không qua mô hình, nên tên và địa chỉ luôn đúng như trong bảng. Câu hỏi kèm việc khác
/// (lịch trình, chỗ ngủ...) hoặc hỏi cả một điểm đến thì mô hình vẫn trả lời, danh sách quán được đưa thêm vào dữ liệu.
/// </summary>
public static partial class TimQuan
{
    public const int MoiLan = 8;
    private const RegexOptions Rx = RegexOptions.Compiled;

    /// <summary>Loại món. Tim: cách gọi quán; Hoi: cách khách gọi; TrongTen: chữ có trong tên quán; Nhan: nhãn ở cột mon; Tru: tên có cụm này thì không tính.</summary>
    private sealed record Mon(string Ten, string Tim, string[] Hoi, string[] TrongTen, string? Nhan = null, string Loai = "quan_an", string? Tru = null)
    {
        public readonly string[] TenGon = TrongTen.Select(t => TextUtil.Normalize(t)).ToArray();
    }

    private static Mon M(string ten, params string[] them) => new(ten, "quán " + ten, [ten, .. them], [ten, .. them]);

    private static readonly Mon[] Mons =
    [
        new("lẩu", "quán lẩu", ["lẩu", "hotpot", "hot pot"], ["lẩu", "hotpot", "hot pot", "kichi", "haidilao"], "lẩu"),
        new("đồ nướng", "quán nướng", ["nướng", "bbq", "barbecue"], ["nướng", "bbq", "barbecue", "grill", "gogi"], "nướng"),
        M("phở"), M("bún chả cá"), M("bún chả") with { Tru = "bún chả cá" }, M("bún bò"), M("bún đậu"), M("bún riêu"), M("bún cá"), M("bún ốc"), M("bún mắm"), M("bún thịt nướng"), M("bún thang"), M("bún quậy"), M("bún nước lèo"), M("bún hến"), M("bún"),
        new("bánh mì", "quán bánh mì", ["bánh mì", "bánh mỳ"], ["bánh mì", "bánh mỳ", "bami"], "bánh mì"),
        M("bánh xèo"), M("bánh cuốn", "bánh ướt"), M("bánh canh"), M("bánh tráng nướng"), M("bánh tráng"), M("bánh bao"), M("bánh khọt"), M("bánh căn"), M("bánh bèo"), M("bánh bột lọc"), M("bánh cống"), M("bánh tằm"), M("bánh đa cua"),
        M("cơm tấm"), M("cơm gà"), M("cơm niêu"), M("cơm hến"), M("cơm lam"), new("cơm", "quán cơm", ["cơm"], ["cơm"], "cơm"),
        M("cháo"), M("xôi"), M("hủ tiếu", "hủ tíu"), M("mì quảng", "mỳ quảng"), M("miến"), M("cao lầu"), M("nem nướng", "nem lụi"), M("phá lấu"), M("lẩu mắm"),
        new("chả cá", "quán chả cá", ["chả cá"], ["chả cá"], null, "quan_an", "bún chả cá"), new("lươn", "quán lươn", ["cháo lươn", "súp lươn", "miến lươn", "quán lươn", "món lươn"], ["lươn"]),
        new("món chay", "quán chay", ["chay"], ["chay", "vegetarian", "vegan", "veggie", "loving hut"], "chay"),
        new("hải sản", "quán hải sản", ["hải sản", "seafood", "đồ biển"], ["hải sản", "seafood"], "hải sản"), M("ốc"), M("cua"),
        new("gà rán", "quán gà rán", ["gà rán", "kfc"], ["gà rán", "kfc", "lotteria", "jollibee", "popeyes", "texas chicken"], "gà rán"),
        new("gà", "quán gà", ["gà"], ["gà"], "món gà"), M("vịt"), new("bít tết", "quán bít tết", ["bít tết", "beefsteak", "steak"], ["bít tết", "beefsteak", "steak", "steakhouse"], "bít tết"), M("bò"), M("dê"),
        new("buffet", "quán buffet", ["buffet"], ["buffet"]),
        new("pizza, món Ý", "quán pizza", ["pizza", "mì ý", "quán ăn ý", "món ý", "đồ ý", "spaghetti"], ["pizza", "pizzeria", "pasta", "italian"], "pizza, món Ý"),
        new("món Hàn", "nhà hàng Hàn Quốc", ["món hàn", "đồ hàn", "hàn quốc", "quán hàn", "nhà hàng hàn", "quán ăn hàn"], ["hàn quốc", "korea", "korean", "seoul", "gogi", "dookki"], "món Hàn"),
        new("món Nhật", "nhà hàng Nhật", ["món nhật", "đồ nhật", "nhật bản", "quán nhật", "nhà hàng nhật", "quán ăn nhật", "sushi", "ramen"], ["nhật bản", "món nhật", "japanese", "sushi", "ramen", "udon", "izakaya", "tokyo"], "món Nhật"),
        new("món Thái", "nhà hàng Thái", ["món thái", "đồ thái", "thái lan", "quán thái", "nhà hàng thái", "quán ăn thái"], ["thái lan", "món thái", "thai", "thaifood"], "món Thái"),
        new("món Hoa", "nhà hàng món Hoa", ["món hoa", "món trung", "đồ trung", "trung quốc", "quán ăn trung", "quán ăn hoa", "món tàu", "dimsum", "dim sum"], ["dimsum", "dim sum", "hồng kông", "hong kong", "tứ xuyên", "trung hoa"], "món Hoa"),
        new("món Ấn", "nhà hàng Ấn Độ", ["món ấn", "đồ ấn", "ấn độ"], ["indian", "ấn độ", "tandoor", "curry", "halal"], "món Ấn"),
        new("món Âu", "nhà hàng món Âu", ["món âu", "đồ âu", "món tây", "đồ tây", "món pháp"], ["bistro", "steak", "steakhouse", "french"], "món Pháp"),
        new("đồ ăn nhanh", "quán đồ ăn nhanh", ["ăn nhanh", "fast food", "burger", "hamburger"], ["burger", "mcdonald's", "burger king", "kfc", "lotteria", "jollibee"], "burger"),
        new("đồ ăn vặt", "quán ăn vặt", ["ăn vặt"], ["ăn vặt"]), new("mì", "quán mì", ["mì", "mỳ"], ["mì", "mỳ"], null, "quan_an", "bánh m"),
        new("trà sữa", "quán trà sữa", ["trà sữa"], ["trà sữa", "milk tea", "bubble tea", "gong cha", "tocotoco", "ding tea", "koi thé", "royaltea", "mixue"], "trà sữa", "ca_phe"),
        new("kem", "quán kem", ["kem"], ["kem", "ice cream", "gelato", "baskin", "dairy queen", "mixue"], "kem", "ca_phe", "bánh kem"), new("chè", "quán chè", ["chè"], ["chè"], null, "ca_phe"),
        new("sinh tố, nước ép", "quán sinh tố", ["sinh tố", "nước ép"], ["sinh tố", "nước ép", "juice", "smoothie"], "sinh tố, nước ép", "ca_phe"),
        new("trà", "quán trà", ["trà chanh", "trà đá", "quán trà", "tiệm trà"], ["trà", "tea"], null, "ca_phe", "trà sữa"),
        new("bánh ngọt", "tiệm bánh ngọt", ["bánh ngọt", "bánh kem", "tiệm bánh", "bánh sinh nhật", "bakery"], ["bakery", "bánh kem", "bánh ngọt", "patisserie"], "bánh ngọt", "banh"),
        new("quán nhậu", "quán nhậu", ["nhậu", "bia hơi", "quán bia", "uống bia"], ["nhậu", "bia", "beer"], null, "bar"),
    ];

    // Cụm từ hỏi chỗ ăn uống. Chu: phần chữ chắc chắn không phải tên nơi, để "quan an ha dong" không bị đọc thành "An Hà"
    private const string KhongPhaiQuan = @"(?<! (?:tham|canh|su|tong|khach|lien|chu|truc))";
    private static readonly Regex HoiQuan = new(KhongPhaiQuan + @" (?:quan (?:an|nao|ngon|re|xa|via|binh dan|gia|o day|gan|khuya|dem|24h|mo (?:cua|khuya|dem|som|toi|24h))|nha hang|hang (?:an|quan)|tiem an|cho (?:nao )?(?:de )?an|cho nao (?:an|ngon)|diem an|noi (?:nao )?(?:de )?an|an (?:uong )?(?:o )?(?:dau|cho nao|quan nao|gi|mon gi)|gi (?:de )?an|gi ngon|an (?:trua|toi|sang|dem|khuya|uong|vat|ngon|chieu)|do an|mon (?:an|gi|ngon)|am thuc|(?:tung|moi|cac|ca|du|3|ba) bua|bua (?:an|sang|trua|toi)|restaurants?|food|eat) ", Rx);
    private static readonly Regex Chu = new(@"(?<= )(?:quan (?:an|nao|ngon|com|pho|lau|cafe|ca phe|nhau|nuoc)|nha hang|hang (?:an|quan)|tiem an|cho an|diem an|noi an|mon an|do an|an (?:uong|gi|trua|toi|sang|dem|khuya|vat|o dau)|ca phe|cafe|ca fe|com trua|com toi)(?= )", Rx);
    private static readonly Regex HoiCaPhe = new(@" (?:ca phe|cafe|cafes|caphe|coffee|ca fe|cf|quan nuoc|do uong|uong nuoc) ", Rx);
    private static readonly Regex HoiBar = new(@" (?:quan bar|bar|pub|beer club|cocktail|uong ruou) ", Rx);
    // Hỏi chỗ bán (không phải hỏi nên ăn món gì)
    private static readonly Regex HoiCho = new(KhongPhaiQuan + @" (?:quan|nha hang|tiem|hang quan|cho (?:nao )?an|noi (?:nao )?an|diem an|an (?:uong )?(?:o )?(?:dau|cho nao)|cho nao|noi nao|o dau|ca phe|cafe|coffee|bar|pub) ", Rx);
    private static readonly Regex HoiMotQuan = new(@" (?:mo cua|may gio|dong cua|gio mo|menu|thuc don|so dien thoai|sdt|dat ban|giao hang|ship|website|facebook) ", Rx);
    private static readonly Regex AnMon = new(@" (?:an|uong|tim|muon|them) ", Rx);
    private static readonly Regex SuQuan = new(@" su quan ", Rx);
    // Hỏi món chứ không hỏi quán ("Hà Đông có món gì ngon"): mô hình trả lời món, kèm danh sách quán
    private static readonly Regex HoiMon = new(@" (?:mon (?:an|ngon|gi|nao|dac trung)|am thuc) ", Rx);
    // "Quán khác", "thêm quán": liệt kê tiếp phần chưa nêu
    private static readonly Regex XinThem = new(@" (?:(?:quan|cho|nha hang|noi|hang|tiem) khac|them (?:quan|nua|vai|may|di|cho)|xem them|nua (?:khong|di|nhe|nao|co)|con (?:quan|cho|nha hang|noi)? ?(?:nao )?(?:nua|khac)|tiep (?:di|theo|nua)|khac (?:khong|di|nua)) |^ (?:them|nua|tiep|khac|con nua|con khong|con nua khong|tiep tuc) $", Rx);
    // Câu có thêm việc khác: để mô hình trả lời, danh sách quán đưa kèm vào dữ liệu
    private static readonly Regex ViecKhac = new(@" (?:lich trinh|len lich|xep lich|ke hoach|tour|may ngay|\d+ ?(?:ngay|n\d+d|dem)|khach san|homestay|resort|nha nghi|hostel|cho ngu|cho nghi|luu tru|thoi tiet|mua nao|di chuyen|duong di|di bang gi|xe buyt|xe khach|bao xa|choi gi|cho choi|di choi|tham quan|check in|mua sam|benh vien|nha thuoc|cay xang|dac san) ", Rx);
    private static readonly Regex LichTrinhRx = new(@" (?:lich trinh|len lich|xep lich|ke hoach|hanh trinh|itinerary|(?:mot|hai|ba|\d+) ?(?:ngay|n\d+d)) ", Rx);
    private static readonly Regex GanDay = new(@" (?:(?:quanh|gan|xung quanh|loanh quanh|khu|canh|ngay|o) (?:khu |vuc )*(?:day|toi|minh|em|to|nha(?! (?:tho|hat|ga|may|van|trang|be|nghi|khach|hang))|cho (?:toi|minh|em|nay|to)|vi tri)|(?:cho|noi) (?:minh|toi|em) (?:dang )?(?:dung|o)|near me|nearby) ", Rx);
    private static readonly Regex NoiDo = new(@" (?:(?:quanh|gan|xung quanh|loanh quanh|o|khu|canh|cho|noi|tren|trong) (?:khu |cho |noi |vuc )*(?:do|day|nay|ay)) ", Rx);
    private static readonly Regex HoiNgonRx = new(@" (?:ngon|noi tieng|dang an|tot nhat|review|danh gia|nhieu sao|chat luong|duoc khen|dong khach) ", Rx);
    private static readonly Regex HoiGioRx = new(@" (?:mo cua|dong cua|gio mo|may gio|khuya|an dem|ban dem|quan dem|xuyen dem|24h|24 24|24 7|con mo|dang mo|mo som) ", Rx);
    private static readonly Regex HoiGiaRx = new(@" (?:re|gia|binh dan|bao nhieu tien|sinh vien|cao cap|sang trong|mac|dat (?:khong|do|tien|qua)) ", Rx);
    private static readonly Regex Quanh = new(@" (?:quanh|gan|lan can|near|around) ", Rx);
    // Câu nêu nơi mới nhưng hỏi chuyện khác ("còn Cầu Giấy có trường nào") thì không phải hỏi quán
    private static readonly Regex HoiViecKhac = new(@" (?:di dau|dep|truong|benh vien|cong an|xe|ve|phong|dia chi|so dien thoai|bao nhieu|may gio|la gi|tai sao|vi sao|thuoc|o dau) ", Rx);

    // Từ đứng trước tên nơi: "quanh Hà Đông", "ở phố Tô Hiệu"
    private static readonly HashSet<string> GioiTu = Tap("quanh gan o tai khu vuc vung quan huyen phuong xa duong pho tp tran canh ben ke dien sat qua den toi ra ve trong tren ngay phia doan truc via dai lo ngo hem ngach " +
        "lang thon ap xom ban cho ga cau ho bien bai dao nui chua truong near around in at of");
    private static readonly HashSet<string> SauTen = Tap("co thi nen an gio hien toi trua sang muon tim dang cho quan nha voi hay hoac va la khong nhe a oi con");
    // Chữ đầu cho biết đây là tên một nơi: "Chợ Hà Đông", "Hồ Tây"
    private static readonly HashSet<string> LoaiNoi = Tap("khu cho ho bien bai cau chua den dinh dai hoc truong benh san ben ga cong quang pho lang thap cang nga toa chung vinhomes vincom aeon lotte landmark times royal keangnam");
    // Không bao giờ là tên nơi khách hỏi
    private static readonly HashSet<string> BoTen = TapCum("chi minh|ho chi minh|trung tam|khu trung tam|binh dan|gia re|an ngon|sinh vien|yen tinh|thanh pho|viet nam|hai san|an uong|ca phe|quan an|ben xe|nha tho|nha ga|khu do thi|buu dien|khu du lich|khu cong nghiep|san bay|dai hoc|truong hoc|benh vien|cong vien|bai bien|ven bien|ven ho|bo ho tay|mien tay|mien trung|mien bac|mien nam|am thuc|dac san|cho noi|dong vui|nha hang|gia dinh|the gioi|quoc te|dia phuong|mon ngon|quan ngon|khu vuc|cho|cho trung tam|ho trung tam|cong vien trung tam|ben xe trung tam|tay nam|dong nam");
    // Tên nơi trùng từ thường dùng: phải viết hoa hoặc có "ở", "quanh", "phường"... đứng trước
    private static readonly HashSet<string> TuThuong = TapCum("tu do|hanh phuc|yen binh|hoa binh|cho moi|can gio|thanh binh|binh minh|dong tam|binh yen|thong nhat|doc lap|doan ket|tan tien|tien bo|tan tao|hoa hop|hung vuong|dong khoi|tuong lai|hy vong|thang loi|hoa hung|binh an|an binh|yen vui|phu hop|thuan loi|thuan tien|an toan|tu nhien|thien nhien|dong phuong|phuong dong|cho lon|ba me|co do|dong que|que huong|hien dai|co dien|vuon hoa|cay xanh|hoa sen|ngoi sao|anh sao|mat troi|rang dong|hoang hon|thanh cong|tan binh|phuong nam|rong vang|hai phong");
    private static readonly HashSet<string> SauMon = Tap("quan an hang tiem hoi bia cafe phe coffee pho bun com lau nuong chay oc sua che kem nhau cha bo ga mi banh nuoc san tam bar pub vit xoi chao");
    private static HashSet<string> Tap(string s) => new(s.Split(' '));
    private static HashSet<string> TapCum(string s) => new(s.Split('|'));

    public static bool CoDuLieu(TravelSnapshot s) => s.QuanAns.Count > 0 && s.KhuVucs.Count > 0;

    // ---------- Chỉ mục ----------
    private static readonly Regex LoaiDuong = new(@"^(?:đường|phố|ngõ|ngách|hẻm|kiệt|quốc lộ|tỉnh lộ|hương lộ|đại lộ|cầu|ql|tl)\b", Rx | RegexOptions.IgnoreCase);
    private static readonly Regex CapHuyen = new(@"^(?:quận|huyện|thị xã|thành phố) (?!\d)", Rx);

    /// <summary>Một nơi để tìm quán quanh đó. Loai như bảng khu_vuc, thêm "duong" (Quans: quán trên đường đó) và "diem_den" (cả điểm đến).</summary>
    public sealed record Noi(string Ten, string Loai, string? Cap, string? Thuoc, string Tinh, double Lat, double Lon, int SoQuan, IReadOnlyList<QuanAn>? Quans = null)
    {
        public bool LaDuong => Loai == "duong";
        /// <summary>"Hà Đông", "phường Mộ Lao", "đường Tô Hiệu", "Hồ Gươm".</summary>
        public string TenGoi => LaDuong ? (LoaiDuong.IsMatch(Ten) ? Ten : "đường " + Ten)
            : Loai is "phuong_xa" or "phuong_xa_cu" && Cap is not null && !Ten.StartsWith(Cap, StringComparison.OrdinalIgnoreCase) ? $"{Cap} {Ten}" : Ten;
        /// <summary>Quận, huyện cũ, không kèm chữ "quận", "huyện": "Hà Đông", "Quận 10".</summary>
        public string? Huyen => Thuoc is null ? null : CapHuyen.Replace(Thuoc, "");
        /// <summary>Tên kèm quận (phường, đường) và tỉnh: "đường Tô Hiệu, Hà Đông, Hà Nội".</summary>
        public string TenDayDu => Ghep(TenGoi, LaDuong || Loai == "phuong_xa_cu" || Loai is "khu" or "dia_danh" && Thuoc is not null && !Thuoc.StartsWith("quận", StringComparison.OrdinalIgnoreCase) ? Huyen : null, Tinh);
        /// <summary>Phần để phân biệt khi trùng tên: "Hà Đông, Hà Nội".</summary>
        public string RoNoi => Loai == "quan_huyen_cu" ? $"{Cap} {Ten}, {Tinh}" : Loai == "phuong_xa" ? $"{TenGoi}, {Tinh}" : Ghep("", Huyen, Tinh);

        private static string Ghep(string dau, params string?[] sau)
        {
            var kq = dau;
            foreach (var x in sau)
                if (x is not null && !TextUtil.Normalize(kq).Contains(TextUtil.Normalize(x.Replace("TP. ", "")))) kq += (kq.Length > 0 ? ", " : "") + x;
            return kq;
        }
    }

    private sealed class ChiMuc
    {
        public readonly Dictionary<string, List<(Noi Noi, string[] Dau)>> Khu = new();
        public readonly Dictionary<string, List<(QuanAn Q, string[] Dau)>> Duong = new();
        public readonly ILookup<string, QuanAn> TheoQuan, TheoPhuong, TheoPhuongCu, TheoTen;
        private readonly ConcurrentDictionary<int, (string Ten, double Tru)> _gon = new();
        private readonly ConcurrentDictionary<int, string> _mon = new();

        /// <summary>Tên không dấu (có khoảng trắng hai đầu) và số km cộng thêm khi xếp: nhà hàng tiệc cưới, tên ghi không dấu xếp sau.</summary>
        public (string Ten, double Tru) GonTen(QuanAn q) => _gon.GetOrAdd(q.Id, _ => TextUtil.Normalize(q.Ten) is var ten
            ? (ten, (TiecCuoi.IsMatch(ten) ? 3 : 0) + (TenViet.IsMatch(ten) && TextUtil.IsBare(q.Ten.ToLowerInvariant().Normalize(NormalizationForm.FormD)) ? 0.5 : 0)) : default);

        /// <summary>Món quán bán, theo tên quán hoặc nhãn trong dữ liệu; rỗng khi không rõ.</summary>
        public string MonCua(QuanAn q) => _mon.GetOrAdd(q.Id, _ =>
        {
            var mon = Mons.Where(m => CoMon(this, q, m)).ToList();
            // "Bún chả" thì thôi "bún"; "kem xôi, chè Thái Lan" là kem, xôi, chè chứ không phải món Thái
            mon.RemoveAll(m => mon.Any(x => x != m && Gon(x.Ten).Contains(Gon(m.Ten))) || m.Ten.StartsWith("món ") && m.Nhan != "chay" && mon.Any(x => !x.Ten.StartsWith("món ")));
            if (mon.Count == 0) return q.Mon ?? "";
            // Thêm nhãn của dữ liệu khi tên quán không nói tới: "Grill garden" có nhãn hải sản
            var ten = mon.Select(m => m.Ten).ToList();
            foreach (var n in q.Mon?.Split(", ") ?? [])
                if (ten.All(t => !Gon(t).Contains(Gon(n).Replace("mon ", "")) && !Gon(n).Contains(Gon(t)))) ten.Add(n);
            return string.Join(", ", ten.Take(3));
        });

        /// <summary>Tên tỉnh, điểm đến: "quán ăn ở Hà Nội" không phải đường Hà Nội ở Huế.</summary>
        public readonly HashSet<string> TinhVaDiemDen;
        public readonly int DaiNhat;

        public ChiMuc(TravelSnapshot s)
        {
            foreach (var k in s.KhuVucs)
            {
                var key = Gon(k.Ten);
                if (key.Length == 0) continue;
                if (!Khu.TryGetValue(key, out var ds)) Khu[key] = ds = [];
                ds.Add((new Noi(k.Ten, k.Loai, k.Cap, k.Thuoc, k.Tinh, k.Lat, k.Lon, k.SoQuan), TextUtil.SurfaceTokens(k.Ten)));
                DaiNhat = Math.Max(DaiNhat, key.Split(' ').Length);
            }
            DaiNhat = Math.Min(DaiNhat, 9);
            foreach (var q in s.QuanAns)
            {
                if (q.Duong is null) continue;
                var ten = TenDuong(q.Duong);
                var key = Gon(ten);
                if (key.Length < 3 || key.Split(' ').Length > 7) continue;
                if (!Duong.TryGetValue(key, out var ds)) Duong[key] = ds = [];
                ds.Add((q, TextUtil.SurfaceTokens(ten)));
            }
            TinhVaDiemDen = s.TinhThanhs.SelectMany(t => t.GomTinhCu.Append(t.Ten)).Concat(s.DiemDens.Select(d => d.Ten)).Concat(s.TenGois.Select(t => t.CachGoi)).Select(Gon).ToHashSet();
            TheoQuan = s.QuanAns.ToLookup(q => q.QuanHuyenCu);
            TheoPhuong = s.QuanAns.ToLookup(q => q.PhuongXa + "|" + q.Tinh);
            TheoPhuongCu = s.QuanAns.ToLookup(q => q.PhuongXaCu + "|" + q.QuanHuyenCu);
            TheoTen = s.QuanAns.ToLookup(q => q.Ten);
        }
    }

    /// <summary>"Ngõ 108 Đường Trần Phú" cũng là quanh đường Trần Phú.</summary>
    private static string TenDuong(string duong) => Regex.Replace(duong, @"^(?:(?:ngõ|ngách|hẻm|kiệt|khu)\b.*?\b)?(?:đường|phố)\s+", "", RegexOptions.IgnoreCase);

    private static readonly ConditionalWeakTable<IReadOnlyList<QuanAn>, ChiMuc> Kho = new();
    private static ChiMuc LayChiMuc(TravelSnapshot s) => Kho.GetValue(s.QuanAns, _ => new ChiMuc(s));

    private static readonly Regex TiecCuoi = new(@" (?:tiec cuoi|hoi nghi|su kien|wedding|convention|palace|sieu thi|tap hoa|dai ly|vat lieu|thuc pham|cty|dich vu) ", Rx);
    private static readonly Regex TenViet = new(@" (?:quan|com|pho|bun|banh|nha hang|oc|hai san|lau|nuong|ngon|tra|xoi|chao|ca phe|bia|am thuc|duong|tiem|chay|tran|nguyen) ", Rx);

    /// <summary>Loại món có tên dài nhất nằm trong một tên: "Bún chả cá Hờn" là bún chả cá, không phải bún chả.</summary>
    private static Mon? MonTheoTen(string ten, Func<Mon, string[]> cum)
    {
        var c = new Cau(ten);
        return Mons.Where(m => m.Tru is null || !ten.Contains(m.Tru, StringComparison.OrdinalIgnoreCase)).Select(m => (Mon: m, So: cum(m).Where(t => CoCum(c, t, TruocTen, true)).Select(t => t.Count(' '.Equals) + 1).DefaultIfEmpty().Max()))
            .Where(x => x.So > 0).OrderByDescending(x => x.So).Select(x => x.Mon).FirstOrDefault();
    }

    private static string Gon(string? s) => TextUtil.Normalize(s ?? "").Trim();
    public static double Km(double a, double b, double c, double d) => Math.Sqrt(Math.Pow((a - c) * 111.32, 2) + Math.Pow((b - d) * 111.32 * Math.Cos(a * Math.PI / 180), 2));

    // ---------- Câu hỏi đã tách từ ----------
    private sealed class Cau
    {
        public readonly string Norm;
        /// <summary>Tu: từ không dấu; Mat: từ còn dấu; Hoa: chữ đầu viết hoa.</summary>
        public readonly string[] Tu, Mat;
        public readonly bool[] Hoa;

        public Cau(string text)
        {
            text = Regex.Replace(text, @"(?<![\p{L}\d])[qQ]\s?\.?\s?(\d{1,2})\b", "Quận $1");      // "q1", "q.10"
            text = Regex.Replace(text, @"(?<![\p{L}\d])[pP]\s?\.?\s?(\d{1,2})\b", "Phường $1");
            text = Regex.Replace(text, @"(?<![\p{L}\d])[qQ]\.\s?(?=\p{L})", "quận ");              // "Q. Hà Đông"
            text = Regex.Replace(text, @"(?<![\p{L}\d])[pP]\.\s?(?=\p{L})", "phường ");
            Norm = TextUtil.Normalize(text);
            Tu = Norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Mat = TextUtil.SurfaceTokens(text);
            if (Mat.Length != Tu.Length) Mat = Tu;
            Hoa = Regex.Matches(text.Normalize(NormalizationForm.FormC), @"[\p{L}\d]+").SelectMany(m => Enumerable.Repeat(char.IsUpper(m.Value[0]), TextUtil.SurfaceTokens(m.Value).Length)).ToArray();
            if (Hoa.Length != Tu.Length || Hoa.All(h => h)) Hoa = new bool[Tu.Length];
        }

        /// <summary>Thứ tự các từ nằm trong một đoạn khớp của Norm.</summary>
        public IEnumerable<int> ViTriTu(Match x)
        {
            var dau = Norm.AsSpan(0, x.Index).Count(' ') - 1;
            return Enumerable.Range(Math.Max(0, dau), x.Value.AsSpan().Count(' ') + 1).Where(i => i < Tu.Length);
        }

        /// <summary>Thứ tự các từ của cụm có khoảng trắng hai đầu, bắt đầu ở vị trí o của Norm.</summary>
        public IEnumerable<int> ViTriTu(int o, int dai) => Enumerable.Range(Norm.AsSpan(0, o + 1).Count(' ') - 1, Norm.AsSpan(o + 1, dai - 2).Count(' ') + 1);

        public string TuO(int i) => i >= 0 && i < Tu.Length ? Tu[i] : "";

        /// <summary>Cụm bắt đầu ở i có đúng dấu không. Gõ không dấu vẫn nhận, nhưng trong một cụm không trộn chữ có dấu với chữ thiếu dấu.</summary>
        public bool DungDau(int i, string[] dang)
        {
            if (i + dang.Length > Mat.Length) return false;
            var coDau = false; var thieu = false;
            for (var k = 0; k < dang.Length; k++)
            {
                if (TextUtil.SameAccents(Mat[i + k], dang[k])) { coDau |= !TextUtil.IsBare(dang[k]); continue; }
                if (!TextUtil.IsBare(Mat[i + k])) return false;
                thieu = true;
            }
            return !(coDau && thieu);
        }

        /// <summary>Câu có tên này không (so cả dấu): "Nguyễn Huệ" không phải "Huế".</summary>
        public bool CoTen(string ten) => ViTriTen(ten).Any();

        /// <summary>Các vị trí có tên này trong câu, khớp cả dấu khi khách gõ có dấu.</summary>
        public IEnumerable<int> ViTriTen(string ten)
        {
            var key = Gon(ten).Split(' ');
            var dang = TextUtil.SurfaceTokens(ten);
            return dang.Length != key.Length ? [] : Enumerable.Range(0, Math.Max(0, Tu.Length - key.Length + 1)).Where(i => Tu.AsSpan(i, key.Length).SequenceEqual(key) && DungDau(i, dang));
        }

        private static readonly string Pho = TextUtil.SurfaceTokens("phố")[0], Duong = TextUtil.SurfaceTokens("đường")[0];

        /// <summary>Từ thứ i là "đường", "phố" (không phải "phở", "thành phố").</summary>
        public bool LaDuong(int i) => TuO(i) switch
        {
            "duong" => TextUtil.IsBare(Mat[i]) || TextUtil.SameAccents(Mat[i], Duong),
            "pho" => TuO(i - 1) != "thanh" && (TextUtil.SameAccents(Mat[i], Pho) || TextUtil.IsBare(Mat[i]) && TuO(i - 1) is not ("quan" or "an" or "hang" or "tiem" or "mon" or "ban" or "bat" or "bun")),
            "lo" => TuO(i - 1) == "dai",
            _ => false,
        };
    }

    // Viết không dấu dễ nhầm ("pho": phở hay phố, "my": mỳ hay Mỹ) nên chỉ nhận khi đứng sau "quán", "ăn", "món"...
    private static readonly HashSet<string> DeNham = Tap("pho com bo ga che chay kem oc mi my de vit mien bun tra chao xoi bia cua nhau lau nuong");
    private static readonly HashSet<string> TruocMon = Tap("quan an hang tiem mon do com thich uong nha lau pho bun them co tim ban them");
    private static readonly HashSet<string> TruocTen = Tap("quan hang tiem an com bun lau restaurant nha mon do");

    private static bool CoCum(Cau c, string cum, HashSet<string> truoc, bool dauCau, bool[]? bo = null)
    {
        var dang = TextUtil.SurfaceTokens(cum);
        var key = Gon(cum).Split(' ');
        if (dang.Length != key.Length) return false;
        for (var i = 0; i + key.Length <= c.Tu.Length; i++)
        {
            if (!c.Tu.AsSpan(i, key.Length).SequenceEqual(key) || !c.DungDau(i, dang) || bo is not null && bo[i]) continue;
            if (key.Length > 1 || !DeNham.Contains(key[0]) || !TextUtil.IsBare(c.Mat[i])) return true;
            if (truoc.Contains(c.TuO(i - 1)) || dauCau && i == 0) return true;
        }
        return false;
    }

    // ---------- Đọc câu hỏi ----------
    /// <summary>Khách muốn tìm quán. Loai: cột loai của quan_an; TenMon: món nếu có; LoiTim: cách gọi, dùng cả khi tìm trên Google Maps.</summary>
    public sealed record YeuCau(string Loai, string? TenMon, string LoiTim)
    {
        public List<Noi> Nois { get; init; } = [];
        /// <summary>Nhiều nơi cùng tên, chưa biết khách hỏi nơi nào.</summary>
        public List<Noi> LuaChon { get; init; } = [];
        /// <summary>Đã chọn một đường, nhưng nơi khác cũng có đường tên này.</summary>
        public List<Noi> CungTen { get; init; } = [];
        /// <summary>Tên nơi khách gõ mà dữ liệu chưa có.</summary>
        public string? NoiLa { get; init; }
        /// <summary>"Gần đây", "gần chỗ mình": chatbot không biết vị trí của khách.</summary>
        public bool QuanhDay { get; init; }
        public bool Khac { get; init; }
        /// <summary>Hỏi cả một điểm đến hoặc kèm việc khác: mô hình trả lời, danh sách quán chỉ là dữ liệu đưa thêm.</summary>
        public bool KemMoHinh { get; init; }
        public bool HoiNgon { get; init; }
        public bool HoiGia { get; init; }
        public bool HoiGio { get; init; }
        /// <summary>Hỏi ăn món gì chứ không hỏi quán.</summary>
        public bool HoiMon { get; init; }
        /// <summary>Hỏi lịch trình: quán dùng để điền vào các bữa ăn.</summary>
        public bool LichTrinh { get; init; }
        /// <summary>Khách xin ghi rõ từng bữa: có cả bữa sáng.</summary>
        public bool TungBua { get; init; }
        /// <summary>Hỏi cả điểm đến ("quán ăn ở Đà Lạt"): nêu trước quán bán món đặc trưng ở đó.</summary>
        public bool CaVung { get; init; }
    }

    private sealed record LoaiQuan(string Loai, string? Mon, string LoiTim, bool Chung);

    private static LoaiQuan? DocQuan(Cau c, bool[] khu)
    {
        var caPhe = HoiCaPhe.IsMatch(c.Norm);
        // "Nem nướng" là nem nướng chứ không phải đồ nướng: lấy món có tên dài nhất
        var mon = Mons.Select(m => (Mon: m, So: m.Hoi.Where(h => CoCum(c, h, TruocMon, false, khu)).Select(h => h.Count(' '.Equals) + 1).DefaultIfEmpty().Max())).Where(x => x.So > 0).OrderByDescending(x => x.So).Select(x => x.Mon).FirstOrDefault();
        if (mon is not null && !(caPhe && mon.Loai == "quan_an")) return new(mon.Loai, mon.Ten, mon.Tim, false);
        if (caPhe && !Regex.IsMatch(c.Norm, @" (?:quan an|nha hang) ")) return new("ca_phe", null, "quán cà phê", false);
        if (HoiBar.IsMatch(c.Norm)) return new("bar", null, "quán bar", false);
        return HoiQuan.IsMatch(c.Norm) ? new("quan_an", null, "quán ăn", true) : null;
    }

    /// <summary>Đọc yêu cầu tìm quán; null khi câu không hỏi quán. truoc: các câu hỏi trước của khách (xem <see cref="CauTruoc"/>), mới nhất trước.</summary>
    public static YeuCau? Doc(TravelSnapshot s, string text, IReadOnlyList<string> truoc) => CoDuLieu(s) ? Doc(LayBoNho(s), text, truoc, 0) : null;

    /// <summary>Nhớ kết quả đọc từng câu: mỗi lượt mới đều phải đọc lại các câu trước của cuộc trò chuyện.</summary>
    private sealed class BoNho(TravelSnapshot s)
    {
        private const int ToiDa = 1000;
        public readonly TravelSnapshot S = s;
        private readonly ConcurrentDictionary<string, (List<DiemDen>, List<string>)> _diemDen = new();
        private readonly ConcurrentDictionary<string, KetQuaNoi> _noi = new();
        private readonly ConcurrentDictionary<string, (string, KhuHoi?, bool)> _khu = new();

        private static T Nho<T>(ConcurrentDictionary<string, T> kho, string text, Func<T> doc)
        {
            if (kho.TryGetValue(text, out var kq)) return kq;
            if (kho.Count >= ToiDa) kho.Clear();
            return kho[text] = doc();
        }

        public (List<DiemDen> Ds, List<string> Nuocs) DiemDen(string text) => Nho(_diemDen, text, () =>
        {
            var nuocs = new List<string>();
            return (TravelRetriever.DetectDestinations(S, text, nuocs), nuocs);
        });

        /// <summary>Tên nơi trong một câu đã hỏi, không xét câu trước đó.</summary>
        public KetQuaNoi Noi(string text) => Nho(_noi, text, () => TimNoi(this, new Cau(text), text, []));

        /// <summary>Khu vực nêu trong một câu, xem <see cref="DocKhu"/>.</summary>
        public (string Text, KhuHoi? Khu, bool CoNoi) Khu(string text) => Nho(_khu, text, () => DocKhu(this, text));
    }

    private static readonly ConditionalWeakTable<TravelSnapshot, BoNho> KhoBoNho = new();
    private static BoNho LayBoNho(TravelSnapshot s) => KhoBoNho.GetValue(s, x => new(x));

    private static YeuCau? Doc(BoNho s, string text, IReadOnlyList<string> truoc, int sau)
    {
        var c = new Cau(text);
        if (SuQuan.IsMatch(c.Norm) || c.Tu.Length is 0 or > 60 || (c.Tu.Length > 12 || truoc.Count == 0) && DocQuan(c, new bool[c.Tu.Length]) is null) return null;
        var tim = TimNoi(s, c, text, truoc);
        var quan = DocQuan(c, tim.Dung);
        var (them, khac, ganDay) = (XinThem.IsMatch(c.Norm), ViecKhac.IsMatch(" " + string.Join(' ', c.Tu.Where((_, i) => !tim.Dung[i])) + " "), GanDay.IsMatch(c.Norm));
        YeuCau Tao(LoaiQuan q, KetQuaNoi n, bool kem) => new(q.Loai, q.Mon, q.LoiTim)
        {
            Nois = n.Nois, LuaChon = n.LuaChon, CungTen = n.CungTen, NoiLa = n.NoiLa, KemMoHinh = kem, HoiNgon = HoiNgonRx.IsMatch(c.Norm), HoiGia = HoiGiaRx.IsMatch(c.Norm), HoiGio = HoiGioRx.IsMatch(c.Norm),
            HoiMon = HoiMon.IsMatch(c.Norm) && !HoiCho.IsMatch(c.Norm), LichTrinh = LichTrinhRx.IsMatch(c.Norm), TungBua = TungBuaRx.IsMatch(c.Norm),
        };
        // Cả điểm đến: câu chỉ xin danh sách ("quán cà phê ở Đà Lạt") thì liệt kê luôn; có ý khác (ngon, giá, view đẹp, lịch trình) thì mô hình trả lời, danh sách quán đưa kèm
        YeuCau? CaDiemDen(LoaiQuan q, KetQuaNoi n)
        {
            if (n.Vung.Count == 0 || !HoiCho.IsMatch(c.Norm) && !LichTrinhRx.IsMatch(c.Norm) && !(q.Mon is not null && AnMon.IsMatch(c.Norm))) return null;
            var y = Tao(q, n with { Nois = n.Vung }, true) with { CaVung = true };
            return khac || y.HoiMon || y.HoiNgon || y.HoiGia || y.HoiGio || y.LichTrinh || !ChiXinDanhSach(s, c, text, q) ? y : LietKeDuoc(s.S, y);
        }

        if (quan is not null)
        {
            if (tim.Co) return Tao(quan, tim, khac || HoiMon.IsMatch(c.Norm) && !HoiCho.IsMatch(c.Norm));
            if (tim.DiemDen) return CaDiemDen(quan, tim);
        }
        YeuCau? HoiQuanhDay() => quan is not null && ganDay && !khac && !tim.DiemDen ? new(quan.Loai, quan.Mon, quan.LoiTim) { QuanhDay = true } : null;
        if (truoc.Count == 0 || sau >= 6) return HoiQuanhDay();

        // Câu ngắn nối tiếp câu hỏi quán: "còn cà phê thì sao", "quán khác", "còn Cầu Giấy?"
        var goc = c.Tu.Length <= 12 ? Doc(s, truoc[0], truoc.Skip(1).ToList(), sau + 1) : null;
        if (goc is { LuaChon.Count: > 0 } && c.Tu.Length <= 6)
        {
            // Khách chọn một trong các nơi cùng tên: "Hà Nội", "quận 10"
            var gan = s.DiemDen(text).Ds.Where(d => s.S.ToaDo.ContainsKey(d.Id)).Select(d => s.S.ToaDo[d.Id]).ToList();
            var hop = goc.LuaChon.Where(n => n.Huyen is not null && c.CoTen(n.Huyen)).ToList();
            if (hop.Count == 0) hop = goc.LuaChon.Where(n => c.CoTen(n.Tinh.Replace("TP. ", "")) || gan.Any(g => Km(g.Lat, g.Lon, n.Lat, n.Lon) < 40)).ToList();
            if (hop.Count > 0) return goc with { Nois = [hop[0]], LuaChon = [] };
        }
        // "Còn Hà Giang?" sau câu hỏi quán: hỏi quán ở cả điểm đến đó
        if (goc is { QuanhDay: false } && quan is null && tim is { DiemDen: true, Vung.Count: > 0 } && ChiNeuTen(s, c, text))
            return goc with { Nois = tim.Vung, LuaChon = [], CungTen = [], NoiLa = null, Khac = false, KemMoHinh = true, LichTrinh = false, CaVung = true } is var noiKhac && goc.KemMoHinh ? noiKhac : LietKeDuoc(s.S, noiKhac);
        if (goc is { QuanhDay: false } && !tim.DiemDen)
        {
            if (tim.Co) return khac || HoiViecKhac.IsMatch(c.Norm) ? null : goc with { Nois = tim.Nois, LuaChon = tim.LuaChon, CungTen = tim.CungTen, NoiLa = tim.NoiLa, Khac = false, KemMoHinh = false, CaVung = false };
            // "Cơm niêu Như Ngọc mở cửa mấy giờ": hỏi riêng một quán, không phải xin danh sách
            if (quan is not null && !HoiMotQuan.IsMatch(c.Norm))
            {
                // "còn quán nào nữa không" giữ loại món của câu trước; "còn cà phê?" đổi sang cà phê
                var q = quan.Chung && them ? new LoaiQuan(goc.Loai, goc.TenMon, goc.LoiTim, true) : quan;
                return goc with { Loai = q.Loai, TenMon = q.Mon, LoiTim = q.LoiTim, Khac = them, KemMoHinh = khac || goc.KemMoHinh && !them, HoiNgon = HoiNgonRx.IsMatch(c.Norm), HoiGia = HoiGiaRx.IsMatch(c.Norm), HoiGio = HoiGioRx.IsMatch(c.Norm) };
            }
            if (them && !khac && (!goc.KemMoHinh || Regex.IsMatch(c.Norm, @" (?:quan|cho an|nha hang) "))) return goc with { Khac = true, KemMoHinh = false };
        }
        // "Gần đó có quán ăn nào": nơi đã nhắc ở các câu trước
        if (quan is not null && !tim.DiemDen && (ganDay || NoiDo.IsMatch(c.Norm)))
            foreach (var n in truoc.Take(4).Select(s.Noi))
            {
                if (n.Nois.Count > 0) return Tao(quan, n, khac);
                if (n.DiemDen) return CaDiemDen(quan, n);
            }
        return HoiQuanhDay();
    }

    /// <summary>Đủ quán để liệt kê thì không cần mô hình.</summary>
    private static YeuCau LietKeDuoc(TravelSnapshot s, YeuCau y)
    {
        var mon = Mons.FirstOrDefault(m => m.Ten == y.TenMon);
        return y with { KemMoHinh = y.Nois.Count != 1 || Quans(s, y.Nois[0], y.Loai, mon, _ => false, MoiLan, chiTrong: true).Ds.Count < (mon is null ? 5 : 3) };
    }

    private static readonly Regex TungBuaRx = new(@" (?:(?:tung|moi|cac|ca|du|3|ba) bua|bua (?:nao|sang)|an sang) ", Rx);
    private static readonly HashSet<string> TuXin = Tap("co nao nhung cac mot so vai may o tai gan quanh khu vuc cho minh toi em tui to voi giup nhe nhi a ah oi chi goi y tim kiem gioi thieu list danh sach liet ke di den toi sap dang muon can hoi biet la thi the vay khong ko k mai hom nay trua toi sang dem bua dia chi ten quan hang tiem nha noi an uong dau va them loai mon kieu xin gium ho ban khach du lich ngay se ve ben trong duoc nua");

    /// <summary>Câu chỉ xin danh sách quán ở một điểm đến: bỏ tên nơi, tên món và từ hỏi thì không còn gì khác.</summary>
    private static bool ChiXinDanhSach(BoNho s, Cau c, string text, LoaiQuan q)
    {
        var con = c.Norm;
        foreach (var t in s.DiemDen(text).Ds.SelectMany(d => s.S.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => Gon(t.CachGoi)).Append(Gon(d.Ten)))
                     .Concat(Mons.FirstOrDefault(m => m.Ten == q.Mon)?.Hoi.Select(Gon) ?? []).Concat(["ca phe", "nha hang"]).OrderByDescending(t => t.Length))
            con = con.Replace(" " + t + " ", " ");
        con = HoiBar.Replace(HoiCaPhe.Replace(con, " "), " ");
        return con.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(TuXin.Contains);
    }

    private static readonly HashSet<string> TuNoiTiep = Tap("con the thi sao vay o tai neu a nhe nhi ha nao va quan an cho noi khu thi the di a u ban");

    /// <summary>Câu chỉ có tên điểm đến và từ nối: "còn Hà Giang?", "Đà Lạt thì sao". "Đi Huế mấy ngày" thì không.</summary>
    private static bool ChiNeuTen(BoNho s, Cau c, string text)
    {
        var con = c.Norm;
        foreach (var t in s.DiemDen(text).Ds.SelectMany(d => s.S.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => Gon(t.CachGoi)).Append(Gon(d.Ten))).OrderByDescending(t => t.Length))
            con = con.Replace(" " + t + " ", " ");
        return con.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(t => TuNoiTiep.Contains(t) && t is not ("di" or "an")) && c.Tu.Length <= 8;
    }

    // ---------- Tìm tên nơi trong câu ----------
    /// <summary>DiemDen: câu nói về cả một điểm đến trong dữ liệu du lịch (Vung: các điểm đến trong nước đó). Dung: những từ là tên nơi.</summary>
    private sealed record KetQuaNoi(List<Noi> Nois, List<Noi> LuaChon, string? NoiLa, bool DiemDen, List<Noi> Vung, bool[] Dung)
    {
        public List<Noi> CungTen { get; init; } = [];
        public bool Co => Nois.Count > 0 || LuaChon.Count > 0 || NoiLa is not null;
    }

    private sealed record Khop(int Dau, int So, string Cum, List<Noi> Ds)
    {
        /// <summary>Nơi càng nhỏ bậc càng thấp: đường, địa danh, khu, phường xã, quận huyện.</summary>
        public int Bac => Ds[0].Loai switch { "duong" => 0, "dia_danh" => 1, "khu" => 2, "phuong_xa_cu" or "phuong_xa" => 3, _ => 4 };
    }

    // "Quán ăn Hàn Quốc ở Cầu Giấy": tên nước chỉ kiểu món ăn
    private static readonly Regex MonNuoc = new(@"(?<= (?:quan|an|mon|hang|do|kieu|thuc) )(?:han quoc|nhat ban|thai lan|trung quoc|dai loan|an do|phap|nga|duc|my|y|mexico|singapore|malaysia)(?= )", Rx);

    // "Bún bò Huế ở Hà Đông", "phở Hà Nội ở Đà Nẵng": tên tỉnh đi liền tên món, nơi cần tìm nằm ở sau
    private static readonly Regex MonVung = new(@"(?<= (?:bun|bo|cha|pho|mi|banh|tam|lau|nuong|canh|ca|tieu|cua|chua|nem|com|ga|cuon|xeo|oc|mam|vit|chao|che) )(?:hue|ha noi|sai gon|hoi an|hai phong|nam dinh|nha trang|thanh hoa|da nang|da lat|quang ngai|quang nam|quang|phu yen|phan thiet|phan rang|ninh binh|ha nam|thai nguyen|binh dinh|quy nhon|long xuyen|chau doc|my tho|can tho|vung tau|lang son|cao bang|bac giang|bac ninh|ha long|quang ninh|nghe an|nam vang)(?= (?:.* )?(?:o(?! dau)|quanh|gan|tai|khu|duong|pho|quan|phuong) )", Rx);

    private static KetQuaNoi TimNoi(BoNho bo, Cau c, string text, IReadOnlyList<string> truoc)
    {
        if (MonVung.Match(c.Norm) is { Success: true } x && TimNoi(bo, c, text, truoc, c.ViTriTu(x).ToHashSet()) is var kq && (kq.Nois.Count + kq.LuaChon.Count > 0 || kq.DiemDen)) return kq;
        return TimNoi(bo, c, text, truoc, []);
    }

    private static KetQuaNoi TimNoi(BoNho bo, Cau c, string text, IReadOnlyList<string> truoc, HashSet<int> tenMon)
    {
        if (tenMon.Count > 0) text = string.Join(' ', c.Mat.Select((t, i) => tenMon.Contains(i) ? "," : t));
        var s = bo.S;
        var m = LayChiMuc(s);
        var dung = new bool[c.Tu.Length];
        KetQuaNoi Khong(bool diemDen, string? la = null, List<Noi>? vung = null) => new([], [], la, diemDen, vung ?? [], dung);
        var (diemDens, nuocs) = bo.DiemDen(text);
        if (diemDens.Any(d => d.PhamVi != "trong_nuoc")) return Khong(true);
        var quanh = Quanh.IsMatch(c.Norm);

        // Mọi cụm từ trùng tên nơi; chồng nhau thì giữ cụm dài hơn, nơi lớn hơn
        var boQua = new bool[c.Tu.Length];
        foreach (var i in Chu.Matches(c.Norm).SelectMany(c.ViTriTu)) boQua[i] = TextUtil.IsBare(c.Mat[i]) || c.Tu[i] is "an" or "quan";
        foreach (var i in tenMon.Concat(TravelRetriever.NotDestinations.SelectMany(t => c.Norm.IndexOf(" " + t + " ", StringComparison.Ordinal) is >= 0 and var o ? c.ViTriTu(o, t.Length + 2) : []))) boQua[i] = true;   // "Thái Bình Dương"
        var tatCa = new List<Khop>();
        for (var i = 0; i < c.Tu.Length; i++)
            for (var so = Math.Min(m.DaiNhat, c.Tu.Length - i); so >= 1; so--)
                if (!boQua.AsSpan(i, so).Contains(true) && KhopTai(m, c, i, so) is { } k) tatCa.Add(k);
        // "Hải An, Hải Phòng": "An Hải" lấn vào chữ "Hải Phòng" nên không phải phường An Hải
        var tenDay = diemDens.SelectMany(d => s.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => t.CachGoi).Append(d.Ten)).SelectMany(t => c.ViTriTen(t).Select(i => (Dau: i, Cuoi: i + Gon(t).Count(' '.Equals)))).ToList();
        tatCa.RemoveAll(k => tenDay.Any(t => k.Dau < t.Dau && k.Dau + k.So > t.Dau && k.Dau + k.So <= t.Cuoi || k.Dau > t.Dau && k.Dau <= t.Cuoi && k.Dau + k.So > t.Cuoi + 1));
        var khops = new List<Khop>();
        foreach (var k in tatCa.OrderByDescending(k => k.So).ThenByDescending(k => TrongSo(k.Ds[0])).ThenBy(k => k.Dau))
            if (khops.All(x => k.Dau >= x.Dau + x.So || x.Dau >= k.Dau + k.So)) khops.Add(k);
        khops = khops.OrderBy(k => k.Dau).ToList();
        // Tên nước ngoài, trừ khi chỉ là một phần của tên nơi trong nước ("phường Mộ Lao" không phải nước Lào) hoặc kiểu món ăn
        if (nuocs.Any(n => n != "Việt Nam"))
        {
            var che = MonNuoc.Matches(c.Norm).SelectMany(c.ViTriTu).Concat(khops.SelectMany(k => Enumerable.Range(k.Dau, k.So))).ToHashSet();
            if (khops.Count + diemDens.Count == 0 || bo.DiemDen(string.Join(' ', c.Mat.Select((t, i) => che.Contains(i) ? "," : t))).Nuocs.Any(n => n != "Việt Nam")) return Khong(true);
        }

        // Cả điểm đến ("quán ăn ở Đà Lạt") chỉ liệt kê theo khu vực khi khách hỏi loanh quanh, gần đó
        var tenDiemDen = diemDens.SelectMany(d => s.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => Gon(t.CachGoi)).Append(Gon(d.Ten))).ToHashSet();
        var tenVung = quanh ? [] : khops.Where(k => k.Bac >= 3 && tenDiemDen.Contains(k.Cum)).ToList();
        khops.RemoveAll(tenVung.Contains);
        foreach (var k in khops) for (var i = k.Dau; i < k.Dau + k.So; i++) dung[i] = true;
        // Vùng của điểm đến: theo đúng tên khách gõ ("Cửa Lò", "Hòa Bình") nếu dữ liệu có nơi đó, không thì quanh trung tâm điểm đến
        List<Noi> Vung() => diemDens.Select(d => tenDiemDen.Where(t => t != "sai gon" && m.Khu.ContainsKey(t) && TextUtil.HasPhrase(c.Norm, t)).SelectMany(t => m.Khu[t]).Select(k => k.Noi)
            .Where(n => n.SoQuan >= 5 && s.ToaDo.TryGetValue(d.Id, out var o) && Km(n.Lat, n.Lon, o.Lat, o.Lon) < 70).MaxBy(TrongSo) ?? CaVung(s, m, d)).OfType<Noi>().Distinct().Take(2).ToList();

        // Nơi cụ thể khách nêu mà dữ liệu chưa có vị trí: "quanh chợ Âm Phủ Đà Lạt"
        var la = GanDay.IsMatch(c.Norm) ? null : LayTenLa(text);
        if (la is not null && (khops.Count > 0 || diemDens.Count > 0))
        {
            var biet = khops.Select(k => k.Cum).Concat(tenDiemDen).Concat(s.TinhThanhs.Select(t => Gon(t.Ten))).SelectMany(x => x.Split(' ')).ToHashSet();
            if (!(quanh || Gon(la).Split(' ')[0] is var dau && (dau == "duong" || LoaiNoi.Contains(dau))) || !Gon(la).Split(' ').TakeWhile(t => !biet.Contains(t)).Any(t => !GioiTu.Contains(t) && !TuDem.Contains(t))) la = null;
        }
        if (la is not null) khops.RemoveAll(k => k.Ds.Max(n => n.SoQuan) < 30 && TextUtil.HasPhrase(TextUtil.Normalize(la), k.Cum));
        // "Đền Mẫu Âu Cơ", "Khu đất ngập nước Láng Sen": đủ tên một điểm tham quan thì không phải "Đền Mẫu" ở Lào Cai, phường Láng ở Hà Nội
        if ((la is not null || khops.Count > 0) && DiemTrongCau(s, c, diemDens) is { } diem && khops.All(k => k.Cum != diem.Ten && (" " + diem.Ten + " ").Contains(" " + k.Cum + " ")))
        {
            var dau = c.ViTriTen(diem.Goi).FirstOrDefault(-1);
            for (var i = dau; i >= 0 && i <= dau + diem.Ten.Count(' '.Equals) && i < dung.Length; i++) dung[i] = true;
            if (dau >= 0) return new([diem.Noi], [], diem.Dung ? null : diem.Goi, false, [], dung);
        }
        if (khops.Count == 0) return Khong(diemDens.Count > 0, la, Vung());

        // Nơi nhỏ nhất (đường, chợ, khu) là nơi được hỏi; quận, tỉnh, điểm đến đi kèm để chọn đúng nơi khi trùng tên
        var chinh = khops.OrderBy(k => k.Bac).First();
        var rong = khops.Where(k => k != chinh).ToList();
        // "phố Huế", "chợ Đà Lạt", "Lăng Chủ tịch Hồ Chí Minh": tên điểm đến là một phần của tên nơi, không phải điểm đến đi kèm
        var toaDo = diemDens.Where(d => s.ToaDo.ContainsKey(d.Id) && !khops.Any(k => s.TenGois.Where(t => t.DiemDenId == d.Id).Select(t => Gon(t.CachGoi)).Append(Gon(d.Ten)).Any(t => (" " + k.Cum + " ").Contains(" " + t + " ")))).Select(d => s.ToaDo[d.Id]).ToList();
        var tinhs = s.TinhThanhs.Where(t => !(" " + chinh.Cum + " ").Contains(TextUtil.Normalize(t.Ten.Replace("TP. ", ""))) && (c.CoTen(t.Ten.Replace("TP. ", "")) || t.GomTinhCu.Any(c.CoTen))).Select(t => t.Ten).ToHashSet();
        var tinhDiemDen = s.TinhThanhs.Where(t => diemDens.Any(d => t.DiemDenIds.Contains(d.Id))).Select(t => t.Ten).ToHashSet();
        List<Noi> Loc(Khop k0)
        {
            var kq = k0.Ds;
            foreach (var k in rong.Where(k => k.Bac > k0.Bac))
            {
                var tens = k.Ds.Where(r => r.Loai == "quan_huyen_cu").Select(r => Gon(r.Ten)).ToHashSet();
                var trong = kq.Where(n => n.Huyen is not null && tens.Contains(Gon(n.Huyen)) || n.LaDuong && n.Quans!.Any(q => tens.Contains(Gon(q.QuanHuyenCu)))).ToList();
                if (trong.Count == 0) trong = kq.Where(n => !(n.LaDuong && tens.Count > 0) && k.Ds.Any(r => Km(n.Lat, n.Lon, r.Lat, r.Lon) <= (k.Bac == 4 ? 10 : 5))).ToList();
                kq = trong;
            }
            // Huyện xa của cùng tỉnh vẫn nhận: "Cần Giờ TP.HCM" cách trung tâm 51 km
            if (toaDo.Count > 0) kq = kq.Where(n => toaDo.Any(t => Km(n.Lat, n.Lon, t.Lat, t.Lon) <= 45) || n.Loai == "quan_huyen_cu" && tinhDiemDen.Contains(n.Tinh)).ToList();
            if (tinhs.Count > 0 && kq.Any(n => tinhs.Contains(n.Tinh))) kq = kq.Where(n => tinhs.Contains(n.Tinh)).ToList();
            return kq;
        }
        var hop = Loc(chinh);
        // "Tô Hiệu, Thanh Trì" mà dữ liệu không có quán nào trên đường đó: tìm theo nơi rộng hơn và nói rõ
        if (hop.Count == 0 && rong.Any(k => k.Bac > chinh.Bac))
        {
            la ??= chinh.Ds[0].TenGoi;
            chinh = rong.Where(k => k.Bac > chinh.Bac).OrderBy(k => k.Bac).First();
            rong = rong.Where(k => k != chinh).ToList();
            hop = Loc(chinh);
        }
        if (hop.Count == 0) return Khong(diemDens.Count > 0, la, Vung());

        // Trùng tên thì ưu tiên nơi gần chỗ đang nói tới
        (double, double)? gan = toaDo.Count > 0 ? toaDo[0] : null;
        if (gan is null && hop.Count > 1)
            foreach (var t in truoc.Take(4))
            {
                if (bo.Noi(t) is { Nois.Count: > 0 } n) { gan = (n.Nois[0].Lat, n.Nois[0].Lon); break; }
                if (bo.DiemDen(t).Ds.FirstOrDefault(d => s.ToaDo.ContainsKey(d.Id)) is { } d) { gan = s.ToaDo[d.Id]; break; }
            }
        var (chon, luaChon) = Chon(hop, gan, n => LaDiemThamQuan(s, n));
        if (chon is null) return new([], luaChon, null, false, [], dung);
        // Hai nơi ngang nhau: "Hà Đông hay Thanh Xuân"
        var hai = rong.Where(k => k.Bac == chinh.Bac).Select(k => Chon(k.Ds, (chon.Lat, chon.Lon)).Chon).OfType<Noi>().FirstOrDefault(x => x != chon && Km(x.Lat, x.Lon, chon.Lat, chon.Lon) is > 0.3 and < 60);
        return new(hai is null ? [chon] : [chon, hai], [], la, false, [], dung) { CungTen = hai is null ? luaChon.Where(n => n.Loai == chon.Loai && n.SoQuan >= 5 && (chon.LaDuong || NhieuCoSo.IsMatch(Gon(chon.Ten)))).ToList() : [] };
    }

    private static readonly HashSet<string> TuDem = Tap("thi thanh do cu moi tinh trung tam noi ngoai vung phia mot nhung cac");

    private static Noi? CaVung(TravelSnapshot s, ChiMuc m, DiemDen d) =>
        m.Khu.TryGetValue(Gon(d.Ten), out var ds) && ds.Where(k => k.Noi.Loai == "quan_huyen_cu").Select(k => k.Noi).MaxBy(n => n.SoQuan) is { } n ? n
        : s.ToaDo.TryGetValue(d.Id, out var t) ? new Noi(Regex.Replace(d.Ten, @"\s*\([^()]*\)", ""), "diem_den", null, null, s.TinhThanhs.FirstOrDefault(x => x.DiemDenIds.Contains(d.Id))?.Ten ?? "", t.Lat, t.Lon, 0) : null;

    private static Khop? KhopTai(ChiMuc m, Cau c, int i, int so)
    {
        var cum = string.Join(' ', c.Tu, i, so);
        var coKhu = m.Khu.TryGetValue(cum, out var khu);
        var coDuong = m.Duong.TryGetValue(cum, out var duong);
        if (!coKhu && !coDuong || BoTen.Contains(cum)) return null;
        var truoc = c.TuO(i - 1);
        if (truoc == "tu" && c.Tu.Skip(i + so).Contains("di")) return null;   // "từ Hà Đông đi Sa Pa"
        var laDuong = c.LaDuong(i - 1);
        var gioiTu = laDuong || GioiTu.Contains(truoc) && !(truoc is "ban" or "cho" && TextUtil.IsBare(c.Mat[i - 1]) && c.Mat.Any(t => !TextUtil.IsBare(t)))
            || truoc == "thi" && c.TuO(i - 2) == "do" || truoc == "cu" && c.TuO(i - 2) is "chung" or "dan";
        if (TuThuong.Contains(cum) && !gioiTu && !c.Hoa.AsSpan(i, so).Contains(true)) return null;
        var riaCau = i == 0 || i + so == c.Tu.Length || SauTen.Contains(c.TuO(i + so)) || c.Hoa[i];

        var ds = new List<Noi>();
        if (coKhu && (so > 1 || cum.Length > 3))
            // Không có "ở", "quanh" đứng trước thì chỉ nhận quận, huyện và nơi có nhiều quán: "bún chả Hương Liên" là tên quán, không phải xã Hương Liên
            ds.AddRange(khu!.Where(k => c.DungDau(i, k.Dau) && (gioiTu || k.Noi.Loai == "quan_huyen_cu" || riaCau && (k.Noi.SoQuan >= 30 || so > 1 && LoaiNoi.Contains(c.Tu[i])))).Select(k => k.Noi));
        // Khách nói rõ "phường Hà Đông" thì không lấy quận Hà Đông
        if (truoc is "quan" or "huyen" or "phuong" or "xa" && ds.Where(n => n.Cap is not null && Gon(n.Cap) == truoc || truoc is "quan" or "huyen" && n.Loai == "quan_huyen_cu").ToList() is { Count: > 0 } dungCap) ds = dungCap;
        // Tên đường không kèm chữ "đường": "ở Tô Hiệu", "bia hơi Tạ Hiện" (ngay sau tên món, gõ đủ dấu, đường có nhiều quán)
        var sauMon = riaCau && (i == 0 || SauMon.Contains(truoc)) && !TextUtil.IsBare(string.Concat(c.Mat[i..(i + so)])) && duong?.Count >= 5;
        if (coDuong && (laDuong || so > 1 && !m.TinhVaDiemDen.Contains(cum) && (gioiTu || riaCau && ds.Count > 0 || sauMon)) && duong!.Where(d => c.DungDau(i, d.Dau)).Select(d => d.Q).ToList() is { Count: > 0 } quans)
        {
            var cacDuong = GomDuong(quans);
            // Nói rõ "đường", "phố", hoặc tên đặt cho đường ở nhiều nơi (Nguyễn Trãi, Lê Lợi): hiểu là đường
            if (laDuong || ds.Count == 0 || cacDuong.Count >= 3 && truoc is not ("phuong" or "xa" or "quan" or "huyen") && ds.All(n => n.Loai is "khu" or "phuong_xa_cu" or "phuong_xa")) ds = cacDuong;
            else ds.AddRange(cacDuong.Where(d => ds.All(n => Km(n.Lat, n.Lon, d.Lat, d.Lon) > 4)));
        }
        return ds.Count == 0 ? null : new(i, so, cum, ds.OrderByDescending(TrongSo).ToList());
    }

    /// <summary>Nhiều thành phố có đường trùng tên: gom quán theo cụm cách nhau dưới 5 km.</summary>
    private static List<Noi> GomDuong(List<QuanAn> quans)
    {
        var cum = new List<List<QuanAn>>();
        foreach (var q in quans)
        {
            if (cum.FirstOrDefault(g => Km(g[0].Lat, g[0].Lon, q.Lat, q.Lon) < 5) is { } g) g.Add(q);
            else cum.Add([q]);
        }
        return cum.Select(g => new Noi(g.GroupBy(q => TenDuong(q.Duong!)).MaxBy(x => x.Count())!.Key, "duong", null, g.GroupBy(q => q.QuanHuyenCu).MaxBy(x => x.Count())!.Key,
            g[0].Tinh, g.Average(q => q.Lat), g.Average(q => q.Lon), g.Count, g)).OrderByDescending(n => n.SoQuan).ToList();
    }

    private static double TrongSo(Noi n) => (n.SoQuan + 1) * (n.Loai switch { "quan_huyen_cu" => 5, "phuong_xa" or "phuong_xa_cu" => 2, "duong" => 1, _ => 0.25 });

    // Trường, bệnh viện, siêu thị: nhiều thành phố có nơi cùng tên
    private static readonly Regex NhieuCoSo = new(@"^(?:truong|dai hoc|hoc vien|benh vien|big c|go|coopmart|lotte|aeon|vincom|vinhomes|cho dem|pho di bo|ga|ben xe) ", Rx);
    private static readonly HashSet<string> ThanhPhoLon = ["Hà Nội", "TP. Hồ Chí Minh", "Đà Nẵng"];

    /// <summary>Chọn một nơi khi trùng tên: gần nơi đang nói tới, hoặc nổi trội hẳn; còn lại thì để khách chọn. LuaChon khi đã chọn được: các nơi cùng tên khác.</summary>
    private static (Noi? Chon, List<Noi> LuaChon) Chon(List<Noi> ds, (double Lat, double Lon)? gan, Func<Noi, bool>? laDiem = null)
    {
        if (gan is { } g)
            foreach (var km in new[] { 15, 45 })
                if (ds.Where(n => Km(n.Lat, n.Lon, g.Lat, g.Lon) <= km).ToList() is { Count: > 0 } gans) { ds = gans; break; }
        // Quận và phường cùng tên ở sát nhau là một nơi
        var rieng = new List<Noi>();
        foreach (var n in ds.OrderByDescending(TrongSo))
            if (rieng.All(r => Km(r.Lat, r.Lon, n.Lat, n.Lon) > (r.LaDuong && n.LaDuong ? 5 : 8) && r.RoNoi != n.RoNoi)) rieng.Add(n);
        // "Chùa Linh Ứng": nơi nhiều quán nhất là chùa ở Đống Đa, nhưng khách du lịch thường hỏi chùa ở Đà Nẵng
        if (gan is null && laDiem is not null && rieng.Count > 1 && !laDiem(rieng[0]) && rieng.FirstOrDefault(laDiem) is { } diem)
            return (null, rieng.OrderBy(n => n == diem ? 0 : Km(n.Lat, n.Lon, diem.Lat, diem.Lon) < 30 ? 1 : 2).Take(5).ToList());
        if (rieng.Count == 1 || TrongSo(rieng[0]) >= 4 * TrongSo(rieng[1])) return (rieng[0], rieng.Skip(1).OrderBy(n => ThanhPhoLon.Contains(n.Tinh) ? 0 : 1).Take(3).ToList());
        return (null, rieng.Take(5).ToList());
    }

    private static readonly Regex TenLa = new(@"(?<!\p{L})(?:loanh\s+quanh|xung\s+quanh|lòng\s+vòng|quanh|gần|gan|cạnh|đối\s+diện|khu\s+vực|khu|ở|tại|(?<d>đường|phố))\s+(?=(?<t>[^?.,!;\n]{2,60}?)(?:\s+(?:có|co|nào|nao|thì|là|nên|ăn|đang|để|cho|với|mà|hiện|giờ|tối|trưa|sáng|quán|quan|nhà\s+hàng|không|khong|ko|nhé|ạ|vậy|đi(?!\s+bộ)|thế|bán|muốn|giá|ngon|rẻ)(?!\p{L})|\s*[?.,!;\n]|\s*$))", Rx | RegexOptions.IgnoreCase);
    // "Vincom Hà Đông có quán nào": không có "ở", "quanh" nhưng mở đầu bằng loại địa danh
    private static readonly Regex TenLaDau = new(@"^\W*(?<t>(?:vincom|aeon|lotte|big\s?c|chợ|hồ|chùa|đền|trường|bệnh\s+viện|khu\s+đô\s+thị|kđt|chung\s+cư|công\s+viên|làng|bến\s+xe|đại\s+học)\s+[^?.,!;\n]{2,50}?)\s+(?:có|co|thì|thi|ăn|an)(?!\p{L})", Rx | RegexOptions.IgnoreCase);
    private static readonly Regex KhongPhaiTen = new(@"^(?:day|do|dau|nay|ay|toi|minh|em|to|gan|quanh|khu|cho (?:nao|nay|do|minh|toi|em|an|de|o|yen|view)|noi|vi tri|dia phuong|nuoc|viet nam|mien|tay (?:nguyen|bac)|dong (?:bac|nam)|nam bo|bac bo|van phong|cong ty|khach san|homestay|resort|sap toi|duoi|tren|ngoai|trong|ben|ca|nhung|cac|moi|view|hang|tiem|nha hang|nha (?:minh|toi|em)|trung tam|bo bien|bien|nui|song|ho|cho|truong|benh vien|san bay|ben xe|ga|cho dem|bai bien|cong vien|thanh pho|pho co|gia dinh|nhom|quan|an|mon)(?: (?:nao|do|day|nay|nhat|hon|khong|thi|gi))?$|^(?:day|do|dau|nay|ay|toi|minh|em|gan|quanh|khu nao|noi|vi tri|mien|nhung|cac|view|mot|trung tam) ", Rx);

    /// <summary>Tên nơi khách gõ mà dữ liệu chưa có, để mở Google Maps tìm giúp.</summary>
    private static string? LayTenLa(string text) =>
        TenLa.Matches(text.Normalize(NormalizationForm.FormC)).Concat(TenLaDau.Matches(text.Normalize(NormalizationForm.FormC))).Select(m => (m.Groups["d"].Success ? m.Groups["d"].Value.ToLowerInvariant() + " " : "") + Regex.Replace(m.Groups["t"].Value.Trim(), @"^(?:khu\s+vực|khu|vùng|chỗ)\s+(?=\p{Lu})", "")).FirstOrDefault(t => t.Length is > 2 and <= 50 && !KhongPhaiTen.IsMatch(Gon(t)));

    // ---------- Chọn quán ----------
    private static bool DungLoai(ChiMuc m, QuanAn q, string loai, Mon? mon)
    {
        if (mon is null) return loai == "quan_an" ? q.Loai is "quan_an" or "do_an_nhanh" : q.Loai == loai;
        return q.Mon is not null && mon.Nhan is not null && q.Mon.Contains(mon.Nhan) || CoMon(m, q, mon);
    }

    /// <summary>Tên quán có món này.</summary>
    private static bool CoMon(ChiMuc m, QuanAn q, Mon mon)
    {
        var ten = m.GonTen(q).Ten;
        if (!mon.TenGon.Any(ten.Contains) || mon.Tru is not null && q.Ten.Contains(mon.Tru, StringComparison.OrdinalIgnoreCase)) return false;
        var c = new Cau(q.Ten);
        return mon.TrongTen.Any(t => CoCum(c, t, TruocTen, true));
    }

    private static readonly Regex KhongPhaiCaPhe = new(@"^(?!.* (?:ca phe|cafe|caphe|coffee|ca fe|cf) ).* (?:tra sua|milk tea|tea|tra|kem|che|mixue|toco\w*|koi|sinh to|nuoc ep|juice) ", Rx);

    /// <summary>Quán quanh một nơi, xếp gần trước, ưu tiên quán có số nhà. Tong: số quán đúng loại trong khu vực; LanCan: phải lấy thêm ở vùng kế bên.</summary>
    private static (List<QuanAn> Ds, int Tong, bool LanCan) Quans(TravelSnapshot s, Noi n, string loai, Mon? mon, Func<QuanAn, bool> daNeu, int can, bool chiTrong = false)
    {
        var m = LayChiMuc(s);
        double Cach(QuanAn q) => Km(n.Lat, n.Lon, q.Lat, q.Lon);
        var trong = (n.Loai switch
        {
            "duong" => n.Quans!,
            "quan_huyen_cu" => m.TheoQuan[n.Ten].Where(q => Cach(q) < 60),
            "phuong_xa" => m.TheoPhuong[n.TenGoi + "|" + n.Tinh],
            "phuong_xa_cu" => m.TheoPhuongCu[n.Ten + "|" + n.Huyen],
            "diem_den" => s.QuanAns.Where(q => Cach(q) <= 10),
            _ => s.QuanAns.Where(q => Cach(q) <= 1.5),
        }).Where(q => DungLoai(m, q, loai, mon)).ToList();
        // Ở khu đô thị, chợ thì gần là chính; ở quận thì ưu tiên quán có địa chỉ rõ
        var (gan, thieu, khacTen) = n.Loai is "khu" or "dia_danh" ? (0.15, 0.5, 0.3) : (0.6, 2.5, 3);
        double Xep(QuanAn q) => Cach(q) + (q.CoSoNha ? 0 : q.DiaChi is not null ? gan : thieu) + m.GonTen(q).Tru + (mon is not null ? CoMon(m, q, mon) ? 0 : khacTen   // món chỉ có ở nhãn, không có trong tên
            : loai == "quan_an" && q.Loai == "do_an_nhanh" ? 0.5 : loai == "ca_phe" && KhongPhaiCaPhe.IsMatch(m.GonTen(q).Ten) ? 1.5 : 0);
        var ten = new HashSet<string>();
        var ds = trong.OrderBy(Xep).Where(q => !daNeu(q) && ten.Add(Gon(q.Ten))).Take(can).ToList();
        if (chiTrong || ds.Count >= Math.Min(can, 4) || trong.Count >= can) return (ds, trong.Count, false);
        var co = trong.ToHashSet();
        var ngoai = s.QuanAns.Where(q => Cach(q) <= 12 && !co.Contains(q) && DungLoai(m, q, loai, mon)).ToList();
        // Nơi vắng quán (lăng, thác, chùa trên núi): mở rộng dần cho tới khi có vài quán
        var xa = n.Loai is "quan_huyen_cu" or "diem_den" ? 8.0 : new[] { 3.0, 6.0, 12.0 }.FirstOrDefault(r => ds.Count + ngoai.Count(q => Cach(q) <= r) >= 3, 12);
        var them = ngoai.Where(q => Cach(q) <= xa).OrderBy(Xep).Where(q => !daNeu(q) && ten.Add(Gon(q.Ten))).Take(can - ds.Count).ToList();
        return ([.. ds, .. them], trong.Count, them.Count > 0);
    }

    private static string DiaChi(QuanAn q, string tinh) => (q.DiaChi is null ? "" : q.DiaChi + ", ") + q.PhuongXa + (q.Tinh == tinh ? "" : ", " + q.Tinh);

    // ---------- Trả lời ----------
    /// <summary>Danh sách quán đưa kèm cho mô hình. Hỏi chung "quán ăn" thì lấy trước quán bán món đặc trưng của điểm đến, rồi mới tới quán gần trung tâm.</summary>
    private static List<QuanAn> QuanKem(TravelSnapshot s, YeuCau y, Noi n)
    {
        var mon = Mons.FirstOrDefault(m => m.Ten == y.TenMon);
        var ds = new List<QuanAn>();
        var m = LayChiMuc(s);
        var chung = mon is null && y.Loai == "quan_an";
        if (chung && DiemDenGan(s, n) is { } d)
        {
            foreach (var dacTrung in s.MonAns.Where(x => x.DiemDenId == d.DiemDen.Id).Select(x => MonTheoTen(x.Ten, k => k.Hoi)).OfType<Mon>().Where(x => x.Loai == "quan_an").Distinct().Take(5))
                ds.AddRange(Quans(s, n, "quan_an", dacTrung, ds.Contains, ds.Count < 4 ? 2 : 1, chiTrong: true).Ds.Where(x => CoMon(m, x, dacTrung)));
        }
        ds.AddRange(Quans(s, n, y.Loai, mon, ds.Contains, 12 - ds.Count).Ds.OrderBy(q => chung && MonTay.IsMatch(m.MonCua(q)) ? 1 : 0));
        return ds;
    }

    private static readonly Regex MonTay = new("pizza|burger|gà rán|kebab|bít tết|món (?:Ý|Pháp|Mexico|Nga|Ấn)", Rx);

    private static readonly ConditionalWeakTable<YeuCau, List<(Noi Noi, List<QuanAn> Ds)>> KhoKem = new();
    private static List<(Noi Noi, List<QuanAn> Ds)> CacQuanKem(TravelSnapshot s, YeuCau y) => KhoKem.GetValue(y, _ => KhoBuaAn.TryGetValue(y, out var bua) && y.Nois.Count > 0 ? [(y.Nois[0], bua)] : y.Nois.Take(2).Select(n => (n, QuanKem(s, y, n))).ToList());

    /// <summary>Phần dữ liệu đưa thêm cho mô hình khi khách hỏi cả điểm đến hoặc hỏi kèm việc khác.</summary>
    public static string NguCanh(TravelSnapshot s, YeuCau y)
    {
        if (KhoBuaAn.TryGetValue(y, out _)) return CachXepBuaAn;
        var m = LayChiMuc(s);
        var phan = new List<string>();
        foreach (var (n, kem) in CacQuanKem(s, y))
        {
            // Quán đã có ở mục CƠ SỞ THAM KHẢO thì không đưa lại, để câu trả lời không nêu một quán hai lần
            var daCo = DiemDenGan(s, n) is { } d ? s.CoSos.Where(x => x.DiemDenId == d.DiemDen.Id && x.Loai is "an_uong" or "do_uong").Select(x => Gon(x.Ten)).ToHashSet() : [];
            var ds = kem.Where(q => !daCo.Contains(Gon(q.Ten))).ToList();
            if (ds.Count > 0)
                phan.Add($"## {y.LoiTim.ToUpper(CultureInfo.GetCultureInfo("vi-VN"))} QUANH {n.TenDayDu} (tên: địa chỉ | món quán bán)\n" +
                         string.Join("\n", ds.Select(q => $"- {q.Ten}: {DiaChi(q, n.Tinh)} | {(m.MonCua(q) is { Length: > 0 } mon ? mon : y.Loai == "quan_an" ? "chưa rõ món" : y.LoiTim)}")));
        }
        if (phan.Count == 0) return "";
        var cach = y.LichTrinh
            ? "Xếp quán ở danh sách này vào các bữa trưa, tối của lịch trình, mỗi bữa một quán khác nhau, viết \"ăn trưa ở **Tên quán** (địa chỉ)\". Khách xin quán cho từng bữa thì bữa nào cũng phải có tên quán."
            : y.HoiMon ? "Khách hỏi món chứ không hỏi quán: kể trước 3 đến 5 món ở mục Ẩm thực, rồi mới nêu 3 đến 5 quán ở đây, chọn quán có món đó trước, mỗi quán một dòng \"- **Tên quán**: địa chỉ\"."
            : $"Khách hỏi quán thì nêu trước tối đa 4 quán hợp ở mục CƠ SỞ THAM KHẢO (nếu có; chỉ lấy mục đúng là {y.LoiTim}, bỏ chợ, khách sạn, sân golf; viết bằng tiếng Việt, không chép câu tiếng Anh), rồi luôn thêm 4 quán ở đây, mỗi quán một dòng \"- **Tên quán**: địa chỉ\". Cả câu trả lời không quá 8 quán.";
        return string.Join("\n\n", phan) + "\n" + cach + " Chép đúng tên và địa chỉ, bỏ phần sau dấu |. Chỉ nói quán bán món nào khi món đó ghi sau dấu |; quán \"chưa rõ món\" thì chỉ nêu tên và địa chỉ." +
               " Danh sách này không có giá, giờ mở cửa, đánh giá: không nói quán ngon, rẻ hay nổi tiếng. Ứng dụng tự gắn link Google Maps vào tên quán.";
    }

    public const string KhiMoHinhBan = "Mô hình AI đang bận nên mình chưa trả lời được trọn câu hỏi, gửi trước bạn danh sách quán có sẵn.\n\n";

    /// <summary>Dựng sẵn chỉ mục lúc khởi động để câu hỏi quán đầu tiên không phải chờ.</summary>
    public static void LamNong(TravelSnapshot s) => Doc(s, "quanh Hà Đông có quán ăn nào", []);

    private static string HoaDau(string t) => t.Length == 0 ? t : char.ToUpper(t[0]) + t[1..];

    /// <summary>Câu trả lời soạn sẵn từ dữ liệu. daTraLoi: các câu trả lời trước, để "quán khác" không nêu lại quán cũ.</summary>
    public static (string TraLoi, List<SourceLink> Nguon) TraLoi(TravelSnapshot s, YeuCau y, IReadOnlyList<string> daTraLoi)
    {
        var nguon = new List<SourceLink>();
        if (y.QuanhDay)
        {
            nguon.Add(GoogleMaps.Nut(HoaDau(y.LoiTim) + " gần chỗ bạn", y.LoiTim + " gần đây"));
            return ($"Mình không biết bạn đang đứng ở đâu. Bạn bấm nút bên dưới để Google Maps tìm {y.LoiTim} quanh chỗ bạn, hoặc nhắn tên khu vực như \"Hà Đông\", \"phố Tô Hiệu\", \"chợ Bến Thành\" để mình liệt kê tên và địa chỉ quán.", nguon);
        }
        if (y.LuaChon.Count > 0)
        {
            var dau = y.LuaChon[0];
            var chung = dau.LaDuong ? dau.TenGoi : dau.Ten;
            return ($"Có nhiều nơi tên {chung}, bạn hỏi nơi nào?\n" + string.Join("\n", y.LuaChon.Select(n => "- " + n.RoNoi)) +
                $"\n\nBạn nhắn thêm tên quận hoặc tỉnh, ví dụ \"{y.LoiTim} ở {(dau.Loai is "quan_huyen_cu" or "phuong_xa" ? dau.RoNoi : $"{chung}, {dau.Huyen ?? dau.Tinh}")}\".", nguon);
        }
        if (y.NoiLa is not null && y.Nois.Count == 0)
        {
            nguon.Add(GoogleMaps.Nut($"{HoaDau(y.LoiTim)} quanh {y.NoiLa}", $"{y.LoiTim} gần {y.NoiLa}"));
            return ($"Mình chưa có danh sách quán quanh {y.NoiLa}. Bạn bấm nút bên dưới để xem {y.LoiTim} ở đó trên Google Maps, hoặc nhắn tên quận, phường, đường gần đó để mình tìm trong dữ liệu.", nguon);
        }

        var mon = Mons.FirstOrDefault(m => m.Ten == y.TenMon);
        // Đã nêu: đúng quán đó, hoặc quán cùng tên mà mô hình lấy từ nguồn khác ("Cafe Tung'" và "Cafe Tùng")
        var daCo = y.Khac ? DaLietKe(s, daTraLoi).Select(x => x.Q.Id).ToHashSet() : [];
        var tenCu = y.Khac ? daTraLoi.SelectMany(t => ChuDam.Matches(t)).Select(x => Gon(x.Groups["ten"].Value)).ToHashSet() : [];
        bool DaNeu(QuanAn q) => daCo.Contains(q.Id) || tenCu.Contains(Gon(q.Ten));
        var sb = new StringBuilder();
        if (y.NoiLa is not null && !y.Khac)
        {
            sb.Append($"Mình chưa có vị trí của {y.NoiLa} trong dữ liệu nên liệt kê theo khu vực rộng hơn.");
            nguon.Add(GoogleMaps.Nut($"{HoaDau(y.LoiTim)} quanh {y.NoiLa}", $"{y.LoiTim} gần {y.NoiLa}, {y.Nois[0].TenDayDu}"));
        }
        var (dem, conNua) = (0, false);
        foreach (var n in y.Nois.Take(2))
        {
            var (ds, tong, lanCan) = Quans(s, n, y.Loai, mon, DaNeu, y.Nois.Count > 1 ? 5 : MoiLan);
            var dacTrung = y.CaVung && !y.Khac && mon is null && y.Loai == "quan_an" && tong > ds.Count;
            if (dacTrung) ds = QuanKem(s, y, n).Take(ds.Count).ToList();
            if (sb.Length > 0) sb.Append("\n\n");
            var (o, noi) = (n.LaDuong ? "trên" : n.Loai is "khu" or "dia_danh" ? "quanh" : "ở", n.TenDayDu);
            if (ds.Count == 0)
                sb.Append(y.Khac ? $"Mình đã nêu hết {y.LoiTim} {o} {noi} có trong dữ liệu." : $"Mình chưa có {y.LoiTim} nào {o} {noi} trong dữ liệu.");
            else
            {
                sb.Append(y.Khac ? $"Thêm {ds.Count} {y.LoiTim} {o} {noi}{(lanCan ? " và lân cận" : "")}:"
                    : tong == 0 ? $"{HoaDau(o)} {noi} mình chưa có {y.LoiTim} nào, đây là {ds.Count} quán ở gần đó{CachXa(n, ds)}:"
                    : lanCan ? $"{HoaDau(y.LoiTim)} {o} {noi} và lân cận{CachXa(n, ds)}:"
                    : tong > ds.Count ? $"{HoaDau(o)} {noi} mình có {tong.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} {y.LoiTim}, đây là {ds.Count} quán{(dacTrung ? ", ưu tiên món đặc trưng và gần trung tâm" : n.Loai is "khu" or "dia_danh" ? " gần nhất" : n.LaDuong ? "" : " gần trung tâm")}:"
                    : $"{HoaDau(y.LoiTim)} {o} {noi}:");
                var i = 0;
                foreach (var q in ds)
                {
                    sb.Append($"\n{++i}. **{q.Ten}**: {DiaChi(q, n.Tinh)}");
                    nguon.Add(GoogleMaps.NutQuan(q));
                }
                dem += ds.Count;
                conNua |= lanCan || tong > ds.Count;
            }
            nguon.Add(GoogleMaps.Nut($"Tìm thêm {y.LoiTim} {o} {n.TenGoi}", $"{y.LoiTim} {o} {n.TenDayDu}"));
        }
        if (dem == 0) return (sb + " Bạn bấm nút bên dưới để tìm trên Google Maps.", nguon);
        sb.Append("\n\n" + BamTen);
        if (y.CungTen.Count > 0 && !y.Khac) sb.Append($" Nếu bạn hỏi {y.CungTen[0].TenGoi} ở {string.Join(" hoặc ", y.CungTen.Select(n => n.RoNoi))} thì nhắn thêm tên nơi đó.");
        if (y.HoiNgon && !y.HoiGia && !y.HoiGio) sb.Append(" Mình chỉ có tên và địa chỉ, không có đánh giá để nói quán nào ngon hơn.");
        else if (new[] { (y.HoiGio, "giờ mở cửa"), (y.HoiGia, "giá"), (y.HoiNgon, "đánh giá") }.Where(x => x.Item1).Select(x => x.Item2).ToList() is { Count: > 0 } thieu)
            sb.Append($" Mình chỉ có tên và địa chỉ, chưa có {string.Join(", ", thieu)} của quán.");
        sb.Append(" Quán có thể đã đổi chỗ hoặc nghỉ bán, bạn xem lại trên bản đồ trước khi đi.");
        if (conNua) sb.Append($" Muốn xem tiếp thì nhắn \"quán khác\"{(y.TenMon is null && y.Loai == "quan_an" ? " hoặc tên món như lẩu, phở, hải sản" : "")}{(y.CaVung ? ", muốn gần chỗ bạn hơn thì nhắn tên phường, đường" : "")}.");
        sb.Append("\n\n" + DongNguon);
        nguon.Add(OSM);
        return (sb.ToString(), nguon);
    }

    /// <summary>", cách khoảng 4 đến 9 km" khi quán không ở sát nơi khách hỏi (đường chim bay).</summary>
    private static string CachXa(Noi n, List<QuanAn> ds)
    {
        var (gan, xa) = (Math.Round(ds.Min(q => Km(n.Lat, n.Lon, q.Lat, q.Lon))), Math.Round(ds.Max(q => Km(n.Lat, n.Lon, q.Lat, q.Lon))));
        return xa < 3 ? "" : gan < xa && gan > 0 ? $", cách khoảng {gan} đến {xa} km" : gan < xa ? $", cách không quá {xa} km" : $", cách khoảng {xa} km";
    }

    public const string BamTen = "Bấm vào tên quán để mở Google Maps.";
    public const string DongNguon = "Nguồn: địa chỉ, bản đồ © các cộng tác viên OpenStreetMap (ODbL), dữ liệu tháng 12/2026.";
    public static readonly SourceLink OSM = new("OpenStreetMap", "https://www.openstreetmap.org/copyright", "ODbL 1.0", "https://opendatacommons.org/licenses/odbl/1-0/");

    // "1. **Tên**: địa chỉ", "- Tên: địa chỉ", "ăn trưa ở **Tên** (địa chỉ)"
    private static readonly Regex DongQuan = new(@"^\s*(?:(?<so>\d+)[.)]|[-*•])\s+(?:\*\*)?(?<ten>[^*\n]+?)(?:\*\*|:|\s\()", Rx);
    private static readonly Regex ChuDam = new(@"\*\*(?<ten>[^*\n]+?):?\*\*", Rx);
    private static readonly Regex HoiChiTiet = new(@" (?:mo cua|may gio|dong cua|gio mo|gia|bao nhieu|menu|thuc don|so dien thoai|sdt|dia chi|o dau|duong di|chi duong|cach di|di the nao|co ngon|ngon khong|danh gia|review|dat ban|con ban|con mo|wifi|dau xe|giu xe|gui xe|giao hang|ship|website|facebook|cho nao) ", Rx);
    private static readonly Regex SoThuTu = new(@" (?:quan|cho|nha hang|cai|dia chi) (?:so |thu )?(?<so>\d|dau tien|dau) ", Rx);

    /// <summary>Các quán đã liệt kê trong những câu trả lời trước (danh sách soạn sẵn hoặc của mô hình), mới nhất trước, kèm số thứ tự. Nhận theo tên và địa chỉ trên cùng một dòng.</summary>
    private static IEnumerable<(int So, QuanAn Q)> DaLietKe(TravelSnapshot s, IReadOnlyList<string> daTraLoi)
    {
        var m = LayChiMuc(s);
        foreach (var t in daTraLoi.Reverse())
        {
            var thu = 0;
            foreach (var dong in t.Normalize(NormalizationForm.FormC).Split('\n'))
            {
                var dau = DongQuan.Match(dong);
                if (dau.Success) thu = dau.Groups["so"].Success ? int.Parse(dau.Groups["so"].Value) : thu + 1;
                foreach (var ten in ChuDam.Matches(dong).Select(x => x.Groups["ten"].Value).Append(dau.Groups["ten"].Value).Distinct())
                    if (m.TheoTen[ten].FirstOrDefault(q => dong.Contains(q.DiaChi ?? q.PhuongXa, StringComparison.Ordinal)) is { } q) yield return (ten == dau.Groups["ten"].Value ? thu : 0, q);
            }
        }
    }

    private static bool NhacTen(string norm, QuanAn q) => Gon(q.Ten) is { Length: >= 5 } ten && TextUtil.HasPhrase(norm, ten);

    /// <summary>Hỏi giờ mở cửa, giá, đường đi... của quán vừa liệt kê ("Bún chả Cầu Đen mở cửa mấy giờ", "quán số 2 ở đâu"): dữ liệu chỉ có tên và địa chỉ nên đưa sang Google Maps.</summary>
    public static (string TraLoi, List<SourceLink> Nguon)? VeQuan(TravelSnapshot s, string hoi, IReadOnlyList<string> daTraLoi)
    {
        var c = new Cau(hoi);
        var so = SoThuTu.Match(c.Norm);
        if (!CoDuLieu(s) || c.Tu.Length > 25 || !so.Success && !HoiChiTiet.IsMatch(c.Norm)) return null;
        var ds = DaLietKe(s, daTraLoi).ToList();
        var thu = so.Success ? int.TryParse(so.Groups["so"].Value, out var n) ? n : 1 : 0;
        if ((ds.FirstOrDefault(x => NhacTen(c.Norm, x.Q)).Q ?? ds.FirstOrDefault(x => x.So == thu).Q) is not { } q) return null;
        if (s.CoSos.Any(x => Gon(x.Ten) == Gon(q.Ten))) return null;   // quán có dữ liệu kỹ hơn (giờ, giá): để mô hình trả lời
        return ($"**{q.Ten}**: {DiaChi(q, "")}.\n\n{ChiCoTen}\n\n{DongNguon}", [GoogleMaps.NutQuan(q), OSM]);
    }

    private const string ChiCoTen = "Mình chỉ có tên và địa chỉ, chưa có giờ mở cửa, giá, số điện thoại hay đánh giá của quán. Bấm vào tên quán để xem trên Google Maps.";

    /// <summary>Các câu khách đã hỏi, mới nhất trước. Bỏ câu hỏi riêng về một quán ("quán số 2 mở cửa mấy giờ"): sau đó "quán khác" vẫn là nói về danh sách trước.</summary>
    public static List<string> CauTruoc(IReadOnlyList<LlmMessage> lichSu, int toiDa) =>
        lichSu.Where((m, i) => m.Role == "user" && !(i + 1 < lichSu.Count && lichSu[i + 1].Content.Contains(ChiCoTen, StringComparison.Ordinal))).Select(m => m.Content).Reverse().Take(toiDa).ToList();

    /// <summary>Quán đã liệt kê ở câu trước mà câu này nhắc lại: đưa lại nút Google Maps của quán đó.</summary>
    public static List<QuanAn> QuanNhacLai(TravelSnapshot s, string hoi, string reply, IReadOnlyList<string> daTraLoi)
    {
        var norm = TextUtil.Normalize(hoi) + "|" + TextUtil.Normalize(reply);
        return DaLietKe(s, daTraLoi).Select(x => x.Q).Where(q => NhacTen(norm, q)).Distinct().Take(MoiLan).ToList();
    }

    /// <summary>Quán trong danh sách đưa kèm mà mô hình đã nhắc tên, theo thứ tự trong câu. Tên ngắn (dưới 6 chữ) chỉ nhận khi được in đậm.</summary>
    public static List<QuanAn> QuanTrongCau(TravelSnapshot s, YeuCau y, string reply) =>
        CacQuanKem(s, y).SelectMany(x => x.Ds).Distinct().Select(q => (Q: q, Pos: q.Ten.Length < 6 ? reply.IndexOf($"**{q.Ten}", StringComparison.Ordinal) : GoogleMaps.ViTri(reply, q.Ten)))
            .Where(x => x.Pos >= 0).OrderBy(x => x.Pos).Select(x => x.Q).ToList();

    /// <summary>In đậm tên quán đứng ngay trước địa chỉ ("- Tên: địa chỉ") để giao diện gắn link vào tên.</summary>
    public static string InDam(TravelSnapshot s, YeuCau y, string reply)
    {
        reply = reply.Normalize(NormalizationForm.FormC);
        foreach (var q in CacQuanKem(s, y).SelectMany(x => x.Ds).Distinct())
            reply = Regex.Replace(reply, $@"(?<![\p{{L}}\d*])(?<mo>\*\*)?{Regex.Escape(q.Ten)}(?<giua>\*\*)?(?<noi>\s*[:(,|–-]\s*)(?<dc>{Regex.Escape(q.DiaChi ?? q.PhuongXa)})",
                m => $"**{q.Ten}**{m.Groups["noi"].Value.Replace(" | ", ": ")}{(m.Groups["mo"].Success && !m.Groups["giua"].Success ? "**" : "")}{m.Groups["dc"].Value}", RegexOptions.IgnoreCase);
        return reply;
    }

    /// <summary>Bỏ tên và địa chỉ quán khỏi câu (giữ nguyên độ dài) trước khi tìm địa điểm tham quan: "phường Ngũ Hành Sơn" trong địa chỉ không phải là nhắc tới Ngũ Hành Sơn.</summary>
    public static string BoDiaChi(string reply, IEnumerable<QuanAn> quans)
    {
        foreach (var x in quans.SelectMany(q => new[] { q.DiaChi, q.Ten, q.PhuongXa }).OfType<string>().Distinct().OrderByDescending(x => x.Length))
            reply = reply.Replace(x, new string('.', x.Length), StringComparison.OrdinalIgnoreCase);
        return reply;
    }
}
