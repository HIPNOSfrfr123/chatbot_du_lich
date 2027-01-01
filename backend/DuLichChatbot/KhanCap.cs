using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Khách ốm, gặp nạn, mất cắp, mất giấy tờ, hoặc hỏi bệnh viện, công an, đại sứ quán, số khẩn cấp.
/// Lúc này ngữ cảnh gửi mô hình chỉ có số khẩn cấp và nơi trợ giúp, không có địa điểm tham quan, để câu trả lời không lạc sang gợi ý đi chơi.
/// Tình huống được nhớ sang câu sau: "t ốm sắp chết" → "nên đi đâu?" vẫn là hỏi nơi khám.
/// </summary>
public static class KhanCap
{
    public enum Loai { YTe, AnNinh, GiayTo, HoiThongTin }

    /// <param name="NguyHiem">Có dấu hiệu nguy hiểm tới tính mạng: câu trả lời phải mở đầu bằng số cấp cứu.</param>
    /// <param name="ChiHoTro">true: chỉ trả lời việc này; false: khách đang hỏi chuyện du lịch, chỉ kèm lời nhắc và nơi khám.</param>
    /// <param name="TuCauTruoc">Tình huống nêu ở câu trước, câu này hỏi tiếp.</param>
    public sealed record TinhHuong(Loai Loai, bool NguyHiem, bool ChiHoTro, bool TuCauTruoc, IReadOnlyList<DiemDen> Noi, bool NoiTuCauTruoc, string? QuocGia)
    {
        public bool HoiCoQuanDaiDien { get; init; }
        /// <summary>Nước của đại sứ quán khách hỏi, khác Việt Nam ("đại sứ quán Hàn Quốc ở Hà Nội").</summary>
        public string? NuocDaiDien { get; init; }
        /// <summary>Chỉ hỏi công an, không hỏi nơi khám.</summary>
        public bool ChiCongAn { get; init; }
        /// <summary>Câu khách kể sự cố (câu này hoặc câu trước).</summary>
        public string Ke { get; init; } = "";
        /// <summary>Hỏi tra cứu ("số cấp cứu ở Thái Lan"), không phải đang gặp nạn.</summary>
        public bool ChiHoi { get; init; }
        /// <summary>Khách nói tới việc tự làm hại mình: trả lời ấm áp, không liệt kê khô khan.</summary>
        public bool TuHai { get; init; }
        /// <summary>Quận, phường... khách nêu ("bệnh viện ở Hà Đông"): xếp nơi gần khu vực đó trước.</summary>
        public TimQuan.KhuHoi? Khu { get; init; }
        public bool NuocNgoai => QuocGia is not null && QuocGia != "Việt Nam";
    }

    public const string BaoHoCongDan = "+84 981 84 84 84";
    public const string BaoHoCongDan2 = "+84 965 41 11 18";

    // ---------- Nhận biết ----------
    // Viết có dấu: khách gõ có dấu thì phải đúng dấu ("đau" khác "đâu", "ốm" khác "ôm"). Cụm có dấu * ở đầu thì gõ không dấu cũng nhận.
    private static readonly string[] YTeNang =
    {
        "*sắp chết", "*gần chết", "*khó thở", "*không thở được", "*bất tỉnh", "ngất", "*bị ngất", "*ngất xỉu", "*co giật", "*đau ngực", "*đau tim", "*đột quỵ", "*tai biến", "*nhồi máu",
        "*tai nạn", "*chảy máu", "*ra máu", "*gãy chân", "*gãy tay", "*gãy xương", "*đuối nước", "*sốc phản vệ", "*cấp cứu", "tự tử", "tự sát", "*không muốn sống", "*rắn cắn", "*hôn mê", "*ngộ độc", "*nguy kịch", "*điện giật", "*ho ra máu",
        "*không cử động được",
    };
    private static readonly string[] TuHai = { "tự tử", "tự sát", "*không muốn sống" };
    private static readonly string[] YTeNhe =
    {
        "ốm", "*bị ốm", "*đang ốm", "*ốm rồi", "*ốm quá", "*ốm nặng", "bị bệnh", "*bi benh", "*đổ bệnh", "*phát bệnh", "sốt", "*bị sốt", "*đang sốt", "*sốt cao", "*sốt xuất huyết", "*đau bụng", "*tiêu chảy", "*nôn", "*buồn nôn", "*ói mửa", "bị ói",
        "*đau đầu", "*chóng mặt", "*đau răng", "*đau họng", "*đau ruột thừa", "bị đau", "*đau quá", "đau lưng", "đau chân", "*bị thương", "*bong gân", "*trật khớp", "*bị bỏng", "*sứa đốt", "*sứa cắn", "*chó cắn", "*khỉ cắn", "*mèo cắn", "*ong đốt",
        "*nổi mẩn", "*cảm nắng", "*say nắng", "*sốc nhiệt", "*say độ cao", "*sốc độ cao", "*trúng gió", "*cảm cúm", "*khám bệnh", "*đi khám", "*nhập viện", "*đi viện", "*vào viện", "*đau dạ dày", "*lên cơn", "*ngã xe", "*té xe", "*bị ngã", "*bị té", "*hết thuốc", "*không khoẻ", "*không khỏe",
    };
    private static readonly string[] GiayToMat =
    {
        "*mất hộ chiếu", "*mất passport", "*mất giấy tờ", "*mất visa", "*mất thị thực", "*mất cccd", "*mất căn cước", "*rơi hộ chiếu", "*rớt hộ chiếu", "*hộ chiếu bị mất", "*passport bị mất", "*mất hết giấy tờ", "*mất hết tiền và hộ chiếu",
        "*mất cái hộ chiếu", "*mất cuốn hộ chiếu", "*làm mất hộ chiếu", "*hộ chiếu hết hạn", "*mất luôn hộ chiếu",
    };
    private static readonly string[] AnNinhGap =
    {
        "*mất ví", "*mất bóp", "*mất điện thoại", "*mất túi", "*mất balo", "*mất hành lý", "*mất vali", "*mất xe", "*mất cắp", "*mất trộm", "*mất đồ", "*mất hết tiền", "*bị mất tiền", "*bị móc túi", "*bị móc ví", "*bị cướp", "*bị giật", "*bị trộm",
        "*bị lừa", "*bị đánh", "*bị hành hung", "*bị quấy rối", "*bị sàm sỡ", "*bị đe dọa", "*bị đe doạ", "*bị bắt cóc", "*bị bắt giữ", "*bị công an", "*bị cảnh sát", "*bị tạm giữ", "*bị theo dõi", "*lạc đường", "*bị lạc", "*lạc con", "*lạc mất", "*mất tích", "*bị chặt chém", "*bị giữ hộ chiếu", "*bị tấn công", "*bị cưỡng",
    };
    private static readonly string[] HoiYTe = { "*bệnh viện", "*phòng khám", "*trạm y tế", "*trung tâm y tế", "*nhà thuốc", "*hiệu thuốc", "*tiệm thuốc", "*mua thuốc", "*xe cứu thương", "*bác sĩ", "*phòng cấp cứu", "*số cấp cứu" };
    private static readonly string[] HoiCongAn = { "*đồn công an", "*công an", "*cảnh sát", "*đồn cảnh sát", "*báo án", "*trình báo" };
    private static readonly string[] HoiSuQuan = { "*đại sứ quán", "*lãnh sự quán", "*sứ quán", "*lãnh sự", "*dsq", "*lsq", "*cơ quan đại diện", "*nộp hồ sơ visa", "*xin visa ở đâu", "*làm visa ở đâu", "*bảo hộ công dân" };
    private static readonly string[] HoiSo = { "*số khẩn cấp", "*số điện thoại khẩn cấp", "*khẩn cấp", "*đường dây nóng", "*cứu hỏa", "*cứu hoả", "*cứu hộ", "*cứu nạn" };

    // Hỏi để phòng xa hoặc cách nói quen miệng: không phải đang gặp nạn
    private static readonly string[] KhongPhai =
    {
        "so bi", "de khong bi", "tranh bi", "khoi bi", "co hay bi", "co bi", "hay bi", "de bi", "phong khi", "so om", "so mat", "de phong", "dau dau khong biet", "dau dau chon", "dau dau qua khong biet", "co so", "khong bi",
        "nuoc sot", "sot vang", "sot me", "sot ca chua", "sot mayonnaise", "sot tuong", "dep muon chet", "nong muon chet", "doi sap chet", "doi gan chet", "buon ngu sap chet", "chan sap chet", "met sap chet vi", "nong sap chet", "thich muon chet", "doi muon chet", "me muon chet", "ngon muon chet",
    };
    private static readonly string[] TenRieng = { "bao tang cong an", "canh sat bien", "bao tang cong an nhan dan", "duong benh vien", "cho benh vien" };
    private static readonly string[] NeuMa = { "neu", "lo", "nho", "gia su", "truong hop", "chang may", "khi bi" };
    private static readonly string[] DaOn = { "khoi roi", "khoe roi", "do roi", "do hon", "on roi", "het om", "het sot", "het dau", "tim thay roi", "tim duoc roi", "khong sao roi", "xong roi", "da kham xong", "khoe lai", "khoi om", "khoi benh" };
    private static readonly string[] YDiChoi =
    {
        "lich trinh", "ke hoach", "tham quan", "choi", "du lich", "tour", "khach san", "homestay", "resort", "ve may bay", "dac san", "check in", "canh dep", "mua sam", "thang may", "thang nao", "mua nao", "may ngay", "an gi ngon", "mon ngon", "quan an", "nha hang",
        "di bien", "tam bien", "ngam", "san may", "gia ve", "gia phong", "bar", "ca phe", "dia diem",
    };

    private static bool Co(string cau, string norm, string[] cumTu, out string? trung)
    {
        string[]? be = null;
        foreach (var c in cumTu)
        {
            var cum = c.TrimStart('*');
            var key = TextUtil.Normalize(cum).Trim();
            if (!TextUtil.HasPhrase(norm, key)) continue;
            be ??= TextUtil.SurfaceTokens(cau);
            var form = TextUtil.SurfaceTokens(cum);
            var words = norm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (be.Length != words.Length) { trung = cum; return true; }
            for (var i = 0; i + form.Length <= be.Length; i++)
                if (Enumerable.Range(0, form.Length).All(k => words[i + k] == TextUtil.Normalize(form[k]).Trim()
                        && (TextUtil.SameAccents(be[i + k], form[k]) || c[0] == '*' && TextUtil.IsBare(be[i + k]))))
                { trung = cum; return true; }
        }
        trung = null;
        return false;
    }

    private static bool Co(string cau, string norm, string[] cumTu) => Co(cau, norm, cumTu, out _);
    private static bool CoKhongDau(string norm, string[] cum) => cum.Any(c => TextUtil.HasPhrase(norm, c));

    private sealed record Doc1(Loai Loai, bool NguyHiem, bool SuQuan, bool TuHai = false, bool ChiHoi = false, bool ChiCongAn = false);

    /// <summary>Đọc riêng một câu. null: câu này không nói tới sự cố.</summary>
    private static Doc1? DocCau(string cau)
    {
        var norm = TextUtil.Normalize(cau);
        if (CoKhongDau(norm, DaOn) || CoKhongDau(norm, TenRieng)) return null;
        var suQuan = Co(cau, norm, HoiSuQuan);
        var hoi = suQuan || Co(cau, norm, HoiYTe) || Co(cau, norm, HoiCongAn) || Co(cau, norm, HoiSo);
        var phongXa = CoKhongDau(norm, KhongPhai) && !TextUtil.HasPhrase(norm, "cap cuu");
        if (!phongXa)
        {
            var neu = CoKhongDau(norm, NeuMa);
            if (Co(cau, norm, GiayToMat)) return new(Loai.GiayTo, false, true);
            // "Số cấp cứu ở Thái Lan là gì" chỉ là hỏi số
            var boSo = Regex.Replace(cau.Normalize(NormalizationForm.FormC), @"(?:số|phòng|so|phong)\s+(?:điện thoại\s+|dien thoai\s+)?(?:cấp cứu|cap cuu)", " ", RegexOptions.IgnoreCase);
            if (Co(boSo, TextUtil.Normalize(boSo), YTeNang)) return new(Loai.YTe, !neu, false, Co(cau, norm, TuHai));
            if (Co(cau, norm, AnNinhGap)) return new(Loai.AnNinh, false, suQuan);
            if (Co(cau, norm, YTeNhe)) return new(Loai.YTe, false, false);
        }
        else if (!hoi) return null;
        if (!hoi) return null;
        return new(!suQuan && Co(cau, norm, HoiYTe) ? Loai.YTe : Loai.HoiThongTin, false, suQuan, ChiHoi: true, ChiCongAn: Co(cau, norm, HoiCongAn) && !Co(cau, norm, HoiYTe));
    }

    private static bool ChuyenSangDiChoi(string cau, DateTime now)
    {
        var norm = TextUtil.Normalize(cau);
        return CoKhongDau(norm, DaOn) || CoKhongDau(norm, YDiChoi) || QuestionParser.Days(cau) is not null || QuestionParser.Months(cau, now).Count > 0;
    }

    private static readonly (string Ten, string Nuoc)[] TenNgan =
    {
        ("mỹ", "Mỹ"), ("đức", "Đức"), ("nga", "Nga"), ("anh", "Vương quốc Anh"), ("ý", "Ý"), ("áo", "Áo"), ("úc", "Úc"), ("pháp", "Pháp"), ("hàn", "Hàn Quốc"), ("nhật", "Nhật Bản"), ("thái", "Thái Lan"), ("lào", "Lào"),
        ("ấn độ", "Ấn Độ"), ("ấn", "Ấn Độ"), ("sing", "Singapore"), ("mã lai", "Malaysia"), ("trung quốc", "Trung Quốc"), ("trung", "Trung Quốc"), ("đài", "Đài Loan (Trung Quốc)"), ("cam", "Campuchia"), ("phi", "Philippines"), ("dubai", "Các Tiểu vương quốc Ả Rập Thống nhất (UAE)"),
    };

    // "ở Mỹ", "sang Nhật", "sứ quán Hàn": tên nước ngắn mà bộ nhận diện chung bỏ qua vì dễ trùng từ thường
    private static string? NuocNgan(string cau, string[] truoc)
    {
        var words = TextUtil.Normalize(cau).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var be = TextUtil.SurfaceTokens(cau);
        if (words.Length != be.Length) return null;
        for (var i = 1; i < words.Length; i++)
        {
            if (!truoc.Contains(words[i - 1])) continue;
            foreach (var (ten, nuoc) in TenNgan)
            {
                var f = TextUtil.SurfaceTokens(ten);
                if (i + f.Length > be.Length || !Enumerable.Range(0, f.Length).All(k => TextUtil.SameAccents(be[i + k], f[k]))) continue;
                return nuoc;
            }
        }
        return null;
    }

    private static readonly string[] SauTenNuoc = { "du", "lich", "thang", "mua", "may", "bao", "tu", "voi", "cung", "co", "nen", "di", "vao", "khi", "choi", "tet", "thi", "mot", "ngay", "tam", "khoang", "dip", "nam", "a", "nhe", "duoc" };

    /// <summary>"Muốn đi nhật", "sang hàn tháng 3": tên nước gọi tắt, chỉ nhận khi đứng sau "đi, sang, qua" và câu dừng ở đó hoặc nối bằng từ quen thuộc.</summary>
    public static string? NuocGoiTat(string cau)
    {
        var words = TextUtil.Normalize(cau).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var be = TextUtil.SurfaceTokens(cau);
        if (words.Length != be.Length) return null;
        for (var i = 1; i < words.Length; i++)
        {
            if (words[i - 1] is not ("di" or "sang" or "qua" or "lich") || i + 1 < words.Length && !SauTenNuoc.Contains(words[i + 1]) && !char.IsDigit(words[i + 1][0])) continue;
            foreach (var ten in (string[])["nhật", "hàn", "thái", "lào", "đức", "pháp", "úc", "mỹ", "sing"])
                if (TextUtil.SameAccents(be[i], TextUtil.SurfaceTokens(ten)[0])) return TenNgan.First(t => t.Ten == ten).Nuoc;
        }
        return null;
    }

    public static TinhHuong? Doc(TravelSnapshot s, string cau, IReadOnlyList<string> truoc, DateTime now, TimQuan.KhuHoi? khu = null)
    {
        if (s.SoKhanCaps.Count == 0) return null;   // CSDL cũ chưa có dữ liệu này
        var day = DocCau(cau);
        var diChoi = ChuyenSangDiChoi(cau, now);
        var tuTruoc = false;
        var keo = cau;
        var chiHoTro = true;
        if (day is not null)
            chiHoTro = day.NguyHiem || day.Loai == Loai.GiayTo || !diChoi;
        else
        {
            var norm = TextUtil.Normalize(cau);
            if (CoKhongDau(norm, DaOn)) return null;
            // "Cảm ơn", "ok": chỉ đáp lại, không đưa danh sách bệnh viện lần nữa
            if (norm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 5 && CoKhongDau(norm, ["cam on", "thanks", "thank you", "ok", "oke", "tam biet"])) return null;
            foreach (var p in truoc.Take(3))
            {
                if (DocCau(p) is { } cu) { day = cu; keo = p; break; }
                if (ChuyenSangDiChoi(p, now)) return null;   // đã sang chuyện khác
            }
            if (day is null) return null;
            // Hỏi tra cứu (bệnh viện ở đâu) xong rồi hỏi chơi gì: không cần nhắc lại
            if (diChoi && (day.ChiHoi || DocCau(truoc[0]) is null)) return null;
            tuTruoc = true;
            chiHoTro = !diChoi;
        }

        var det = TravelRetriever.Detect(s, cau, truoc, now);
        var noi = det.Destinations.ToList();
        if (noi.Count == 0 && (det.Origin ?? det.Near) is { } o) noi.Add(o);
        var tuCauTruoc = det.FromPrevious;
        string? nuoc = NuocNgan(cau, ["o", "tai", "ben", "sang", "qua", "tu", "den", "nuoc", "toi"]);
        var nuocTen = det.CountriesFound.Where(c => c != "Việt Nam").ToList();
        nuoc ??= nuocTen.FirstOrDefault();
        // Chưa rõ nơi: tìm lại trong các câu trước (câu báo ốm thường không nhắc tên nơi)
        if (noi.Count == 0 && nuoc is null && det.Provinces.Count == 0)
            foreach (var p in truoc)
            {
                var d = TravelRetriever.Detect(s, p, [], now);
                var ds = d.Destinations.ToList();
                if (ds.Count == 0 && (d.Near ?? d.Origin) is { } x) ds.Add(x);
                var nc = NuocNgan(p, ["o", "tai", "ben", "sang", "qua", "di", "den", "nuoc", "toi"]) ?? d.CountriesFound.FirstOrDefault(c => c != "Việt Nam");
                if (ds.Count == 0 && nc is null) continue;
                noi = ds; nuoc = nc; tuCauTruoc = true;
                break;
            }
        if (noi.Count == 0 && nuoc is null && det.Provinces.Count > 0)
            noi = det.Provinces.SelectMany(t => t.DiemDenIds).Distinct().Take(3).Select(id => s.DiemDens.First(d => d.Id == id)).ToList();

        // "Đại sứ quán Hàn Quốc": nước đi ngay sau chữ "sứ quán" là nước của cơ quan đó, không phải nơi khách đang ở
        string? daiDien = null;
        if (day.SuQuan)
        {
            var norm = TextUtil.Normalize(cau);
            daiDien = NuocNgan(cau, ["quan"]);
            if (daiDien is null && !Regex.IsMatch(norm, @"\b(?:quan|su|dsq|lsq) (?:cua )?(?:viet nam|vn|minh)\b"))
                daiDien = nuocTen.FirstOrDefault(c => Regex.IsMatch(norm, @"\b(?:quan|dsq|lsq) (?:cua |nuoc )?" + Regex.Escape(TextUtil.Normalize(Regex.Replace(c, @"\s*\(.*\)", "")).Trim()) + @"\b"));
            // "Xin visa Mỹ thì đến đâu, lãnh sự quán ở Sài Gòn": nước nêu ở chỗ khác trong câu, còn nơi ở là trong nước
            if (daiDien is null && !Regex.IsMatch(norm, @"\b(?:viet nam|vn)\b"))
                daiDien = NuocNgan(cau, ["visa", "thuc"]) ?? (noi.Any(d => d.PhamVi == "trong_nuoc") ? nuocTen.FirstOrDefault() : null);
            if (daiDien == "Việt Nam") daiDien = null;
        }
        if (noi.Count > 1 && !det.Compare && det.Origin is null) noi = noi.Take(2).ToList();
        var quocGia = noi.Count > 0 ? noi[0].QuocGia : nuoc;
        if (daiDien is not null && noi.Count == 0) quocGia = nuoc == daiDien ? null : nuoc;
        return new TinhHuong(day.Loai, day.NguyHiem, chiHoTro, tuTruoc, noi, tuCauTruoc, quocGia) { HoiCoQuanDaiDien = day.SuQuan, NuocDaiDien = daiDien, TuHai = day.TuHai, ChiCongAn = day.ChiCongAn, ChiHoi = day.ChiHoi, Ke = TextUtil.Normalize(keo), Khu = khu is not null && noi is [var n] && n.Id == khu.DiemDen.Id ? khu : null };
    }

    // ---------- Ngữ cảnh cho mô hình ----------
    private static string Ngay(string iso) => DateTime.TryParse(iso, CultureInfo.InvariantCulture, out var d) ? d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : iso;

    private static string So(SoKhanCap x) =>
        (x.CapCuu == x.CanhSat && x.CuuHoa == x.CanhSat ? $"gọi {x.CapCuu} cho mọi trường hợp (cấp cứu, cảnh sát, cứu hỏa)"
            : $"cấp cứu y tế {x.CapCuu}; {(x.QuocGia == "Việt Nam" ? "công an" : "cảnh sát")} {x.CanhSat}; cứu hỏa {x.CuuHoa}") +
        (x.CanhSatDuLich is null ? "" : $"; cảnh sát du lịch {x.CanhSatDuLich}") + "." + (x.GhiChu is null ? "" : " " + x.GhiChu);

    private static string Dong(HoTro h) => $"- {h.Ten}" + (h.TenBanDia is null ? "" : $" (tên bản địa: {h.TenBanDia})") + (h.DiaChi is null ? "; chưa có địa chỉ, khách xem bản đồ ở cuối câu trả lời" : $"; địa chỉ: {h.DiaChi}") +
        (h.KhoangCach is > 8 ? $"; cách {(h.KhoangCach > 40 ? "rất xa, " : "")}khoảng {h.KhoangCach.Value.ToString("0", CultureInfo.InvariantCulture)} km đường chim bay" : "") +
        (h.DienThoai is null ? "" : $"; điện thoại: {h.DienThoai}") + (h.Website is null || h.Loai is "benh_vien" or "cong_an" ? "" : $"; web: {h.Website}");

    private static readonly Regex TreNho = new(@" (?:em be|be nha|be bi|be dang|be sot|tre em|tre nho|con (?:minh|toi|em|tui|to|nha|be|nho|trai|gai|bi|sot)|chau (?:minh|toi|em|nha|be|nho|bi|sot)|so sinh) ", RegexOptions.Compiled);
    public static List<HoTro> BenhVien(TravelSnapshot s, TinhHuong t)
    {
        var ds = t.Khu is { } k ? [.. TimQuan.BenhVienGan(s, k), .. GanKhu(s, k, "benh_vien").Take(3)] : t.Noi.SelectMany(d => s.HoTros.Where(h => h.Loai == "benh_vien" && h.DiemDenId == d.Id).Take(t.Noi.Count > 1 ? 2 : 4)).ToList();
        // Trẻ nhỏ ốm thì bệnh viện nhi lên đầu, người lớn thì xuống cuối
        var tre = TreNho.IsMatch(t.Ke);
        return ds.OrderBy(h => TextUtil.HasPhrase(TextUtil.Normalize(h.Ten), "nhi") == tre ? 0 : 1).ToList();
    }
    private static IEnumerable<HoTro> GanKhu(TravelSnapshot s, TimQuan.KhuHoi k, string loai) => s.HoTros.Where(h => h.Loai == loai && h.DiemDenId == k.DiemDen.Id)
        .Select(h => h.ViDo is { } a && h.KinhDo is { } b ? h with { KhoangCach = TimQuan.Km(a, b, k.Noi.Lat, k.Noi.Lon) } : h).OrderBy(h => h.KhoangCach ?? 99);
    private static List<HoTro> CongAn(TravelSnapshot s, TinhHuong t) => t.Khu is { } k ? GanKhu(s, k, "cong_an").Take(2).ToList() : t.Noi.SelectMany(d => s.HoTros.Where(h => h.Loai == "cong_an" && h.DiemDenId == d.Id).Take(2)).ToList();

    private static List<HoTro> DaiDienVietNam(TravelSnapshot s, string quocGia, IReadOnlyList<DiemDen> noi)
    {
        var ds = s.HoTros.Where(h => h.NuocDaiDien == "Việt Nam" && h.QuocGia == quocGia).ToList();
        if (ds.Count == 0 && quocGia.StartsWith("Ma Cao")) ds = s.HoTros.Where(h => h.NuocDaiDien == "Việt Nam" && h.QuocGia.StartsWith("Hồng Kông")).ToList();
        return ds.OrderBy(h => noi.Any(d => d.Id == h.DiemDenId) ? 0 : 1).ThenBy(h => h.Loai == "dai_su_quan" ? 0 : 1).Take(6).ToList();
    }

    private static List<HoTro> DaiDienNuocNgoai(TravelSnapshot s, TinhHuong t) => t.NuocDaiDien is null ? []
        : s.HoTros.Where(h => h.QuocGia == "Việt Nam" && h.NuocDaiDien == t.NuocDaiDien && (t.Noi.Count == 0 || !t.Noi.Any(d => s.HoTros.Any(x => x.NuocDaiDien == t.NuocDaiDien && x.DiemDenId == d.Id)) || t.Noi.Any(d => d.Id == h.DiemDenId))).ToList();

    /// <summary>Mọi cơ sở hỗ trợ đã đưa vào ngữ cảnh của tình huống này.</summary>
    private static List<HoTro> DaDua(TravelSnapshot s, TinhHuong t)
    {
        var ds = new List<HoTro>();
        if (t.Loai is Loai.YTe || t.Loai == Loai.HoiThongTin && !t.HoiCoQuanDaiDien && !t.ChiCongAn) ds.AddRange(BenhVien(s, t));
        if (t.Loai is Loai.AnNinh or Loai.GiayTo or Loai.HoiThongTin && !(t.HoiCoQuanDaiDien && t.Loai == Loai.HoiThongTin)) ds.AddRange(CongAn(s, t));
        if (t.NuocNgoai && (t.Loai != Loai.YTe || t.ChiHoTro)) ds.AddRange(DaiDienVietNam(s, t.QuocGia!, t.Noi));
        ds.AddRange(DaiDienNuocNgoai(s, t));
        return ds.DistinctBy(h => h.Id).ToList();
    }

    public static string NguCanh(TravelSnapshot s, TinhHuong t, DateTime now)
    {
        var sb = new StringBuilder();
        var noi = t.Khu is { } k ? k.Noi.TenDayDu : t.Noi.Count > 0 ? string.Join(", ", t.Noi.Select(d => d.Ten)) + (t.NuocNgoai ? $" ({t.QuocGia})" : "") : t.QuocGia;
        if (t.ChiHoTro) sb.AppendLine($"Hôm nay: {now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.");
        sb.AppendLine("## KHÁCH CẦN TRỢ GIÚP" + (t.ChiHoTro ? " (chỉ trả lời việc này, không gợi ý chỗ chơi)" : ""));
        sb.AppendLine("- Tình huống: " + t.Loai switch
        {
            Loai.YTe => t.NguyHiem ? "khách hoặc người đi cùng ốm nặng, tai nạn, có dấu hiệu nguy hiểm" : "khách ốm, bị thương nhẹ hoặc cần nơi khám",
            Loai.AnNinh => "khách mất đồ, bị hại hoặc bị lạc",
            Loai.GiayTo => "khách mất hộ chiếu hoặc giấy tờ",
            _ => "khách hỏi nơi trợ giúp hoặc số liên hệ",
        } + (t.TuCauTruoc ? " (nêu ở câu trước; câu này hỏi tiếp, \"đi đâu\" nghĩa là đến đâu để được giúp)" : "") + ".");
        sb.AppendLine("- Nơi: " + (noi is null ? (t.NguyHiem ? "chưa biết. Đưa số gọi ngay trước, rồi hỏi" : "chưa biết. Hỏi") + " khách đang ở tỉnh, thành phố hoặc nước nào."
            : noi + (t.NoiTuCauTruoc ? ". Nơi này lấy từ câu trước, có thể khách chưa tới: nói rõ danh sách là cho nơi này, nếu đang ở chỗ khác thì nhắn tên nơi đó." : ".")
              + (t.Noi.Count == 0 && t.Loai == Loai.YTe ? " Chưa biết thành phố: đưa số gọi trước rồi hỏi khách đang ở thành phố nào để chỉ bệnh viện." : "")));
        sb.AppendLine("### Số gọi khẩn cấp");
        var so = s.SoKhanCaps.FirstOrDefault(x => x.QuocGia == (t.QuocGia ?? "Việt Nam"));
        if (so is not null) sb.AppendLine($"- {so.QuocGia}: {So(so)}");
        if (t.QuocGia is null) sb.AppendLine("- Nếu khách ở nước khác: nhắn tên nước để lấy đúng số.");
        if (t.NuocNgoai || t.Loai == Loai.GiayTo && t.QuocGia is null || t.HoiCoQuanDaiDien && t.NuocDaiDien is null)
            sb.AppendLine($"- Tổng đài bảo hộ công dân Việt Nam ở nước ngoài (Cục Lãnh sự, Bộ Ngoại giao): {BaoHoCongDan} hoặc {BaoHoCongDan2}.");
        var ds = DaDua(s, t);
        void Muc(string ten, Func<HoTro, bool> chon)
        {
            var l = ds.Where(chon).ToList();
            if (l.Count == 0) return;
            sb.AppendLine("### " + ten);
            foreach (var h in l) sb.AppendLine(Dong(h));
        }
        Muc("Bệnh viện, trung tâm y tế", h => h.Loai == "benh_vien");
        Muc("Công an", h => h.Loai == "cong_an");
        Muc("Cơ quan đại diện Việt Nam" + (t.NuocNgoai ? " ở " + t.QuocGia : ""), h => h.NuocDaiDien == "Việt Nam");
        Muc($"Cơ quan đại diện của {t.NuocDaiDien} tại Việt Nam", h => h.NuocDaiDien is not null and not "Việt Nam");
        if (t.NuocNgoai && t.Loai != Loai.YTe && !ds.Any(h => h.NuocDaiDien == "Việt Nam"))
            sb.AppendLine($"- Chưa có dữ liệu cơ quan đại diện Việt Nam đặt tại {t.QuocGia}: khách gọi tổng đài bảo hộ công dân để được nối đúng nơi phụ trách.");
        if (t.NuocDaiDien is not null && !ds.Any(h => h.NuocDaiDien == t.NuocDaiDien))
            sb.AppendLine($"- Chưa có dữ liệu cơ quan đại diện của {t.NuocDaiDien} tại Việt Nam: nói rõ là chưa có.");
        if (t.Loai == Loai.GiayTo)
            sb.AppendLine(t.NuocNgoai || t.QuocGia is null
                ? "### Các bước khi công dân Việt Nam mất hộ chiếu ở nước ngoài\n- Bước 1: đến đồn cảnh sát gần nhất trình báo, xin giấy xác nhận.\n- Bước 2: liên hệ cơ quan đại diện Việt Nam để xin hộ chiếu theo thủ tục rút gọn về nước; mang giấy xác nhận, ảnh chân dung và giấy tờ tùy thân Việt Nam nếu còn.\n- Bước 3: hỏi cơ quan đại diện về hồ sơ, lệ phí, thời hạn; không tự nêu con số."
                : "### Khi mất giấy tờ trong nước\n- Trình báo tại công an phường, xã nơi mất; muốn đi máy bay, nhận phòng thì hỏi hãng bay, nơi ở về giấy tờ thay thế.");
        if (t.Loai == Loai.AnNinh && t.QuocGia is null or "Việt Nam" && !ds.Any(h => h.Loai == "cong_an"))
            sb.AppendLine("- Chưa có địa chỉ công an đã đối chiếu cho nơi này (nhiều trụ sở đổi sau sáp nhập 2025): khách gọi 113 hoặc đến công an phường, xã gần nhất, lễ tân nơi ở sẽ chỉ.");
        sb.AppendLine("### Cách trả lời");
        if (!t.ChiHoTro)
            sb.AppendLine("- Khách vẫn đang hỏi chuyện du lịch: câu đầu hỏi thăm và nhắc nơi khám hoặc số gọi ở trên trong một câu, sau đó trả lời câu hỏi, chọn phần nhẹ nhàng, không leo núi, không đi xa.");
        else
        {
            sb.AppendLine(t.NguyHiem ? $"- Câu đầu tiên: bảo khách gọi ngay {so?.CapCuu}, nhờ người bên cạnh giúp, không tự lái xe. Tiếp theo là lời dặn sơ cứu (nếu có ở dưới), cuối cùng mới tới 2 đến 3 bệnh viện ở trên kèm địa chỉ. Viết thật ngắn. Không viết câu \"gọi cấp cứu khi có khó thở, đau ngực...\" vì khách đang cần gọi rồi."
                : t.ChiHoi ? "- Khách chỉ hỏi để biết: trả lời đúng điều được hỏi ngay câu đầu, không giục khách gọi, không liệt kê số khách không hỏi. Dưới 80 từ."
                : t.Loai == Loai.YTe && noi is null ? "- Chưa có dấu hiệu nguy hiểm: câu đầu hỏi thăm, rồi hỏi khách đang ở tỉnh, thành phố hoặc nước nào và có triệu chứng gì để chỉ nơi khám. Sau đó một câu: khi nặng thì gọi số nào. Không mở đầu bằng \"gọi ngay\"."
                : "- Trả lời thẳng nơi cần đến, kèm địa chỉ và số gọi ở trên. Viết ngắn, dưới 120 từ.");
            if (ds.Any(h => h.KhoangCach is > 8)) sb.AppendLine("- Nơi nào ở trên ghi khoảng cách thì nói khoảng cách đó, để khách chọn nơi gần.");
            bool Ke(params string[] k) => k.Any(x => TextUtil.HasPhrase(t.Ke, x));
            if (t.Loai == Loai.AnNinh && !t.ChiHoi) sb.AppendLine("- Mất ví, thẻ, điện thoại, tiền: " + (Ke("cuop", "giat", "de doa", "tan cong", "danh", "hanh hung", "theo doi", "quay roi", "sam so") ? "trước hết đến chỗ đông người, an toàn rồi gọi số ở trên; sau đó " : "") + "(1) gọi ngân hàng khóa thẻ, gọi nhà mạng khóa SIM; (2) trình báo công an, cảnh sát và xin giấy xác nhận; (3) hết tiền thì nhờ người nhà chuyển tiền, ở nước ngoài thì hỏi thêm cơ quan đại diện Việt Nam. Chỉ nói bước hợp với điều khách kể.");
            // Sơ cứu theo Tổ chức Y tế Thế giới (who.int, tờ thông tin về bệnh dại và rắn cắn)
            if (Ke("cho can", "meo can", "khi can", "doi can", "chuot can"))
                sb.AppendLine("- Ngay câu đầu: rửa vết cắn bằng xà phòng dưới vòi nước chảy khoảng 15 phút, rồi đi khám ngay trong ngày để bác sĩ xem có cần tiêm phòng dại không, kể cả vết nhỏ.");
            if (Ke("ran can"))
                sb.AppendLine("- Dặn: tránh xa con rắn, nằm yên và giữ yên chỗ bị cắn, tháo nhẫn, vòng; không garô, không rạch, không hút vết cắn.");
            if (Ke("ngat", "bat tinh", "hon me", "ngat xiu"))
                sb.AppendLine("- Khách đã nói có người ngất: đây là việc cần xe cấp cứu, không gợi ý tự chở hay đi taxi. Ngay sau số gọi, dặn: gọi số cấp cứu, bật loa ngoài, xem người đó còn thở không và làm theo hướng dẫn của tổng đài. Bệnh viện nêu sau cùng, mở đầu bằng \"Bệnh viện gần đó:\".");
            if (!t.NuocNgoai && Ke("cccd", "can cuoc", "giay to", "mat vi", "mat bop"))
                sb.AppendLine("- Nếu mất căn cước: căn cước điện tử trong ứng dụng VNeID dùng thay được khi cần giấy tờ; việc cấp lại thẻ thì hỏi công an khi trình báo.");
            if (Ke("lac con", "lac mat", "mat tich", "lac chau", "lac em"))
                sb.AppendLine("- Dặn: báo ngay bảo vệ, lễ tân hoặc ban quản lý nơi đó để phát loa; một người ở lại chỗ lạc nhau; chuẩn bị ảnh và mô tả quần áo để đưa công an, cảnh sát." + (t.NuocNgoai ? "" : " Trẻ em bị lạc ở Việt Nam thì gọi thêm 111."));
            if (!t.ChiHoi) sb.AppendLine(t.Loai == Loai.YTe ? "- Dưới câu trả lời có sẵn nút \"Bệnh viện gần chỗ bạn\" mở Google Maps theo vị trí của khách: nhắc trong một câu." : "- Dưới câu trả lời có sẵn nút mở Google Maps tìm " + (t.NuocNgoai ? "đồn cảnh sát" : "công an") + " gần chỗ khách: nhắc trong một câu.");
            sb.AppendLine("- Chỉ nêu số hợp với việc khách gặp, không liệt kê cả danh sách số" + (t.Loai == Loai.YTe ? "." : " (mất đồ thì không nhắc cứu hỏa, cứu nạn)."));
            if (t.TuHai) sb.AppendLine("- Khách nói tới việc không muốn sống hoặc tự làm hại mình: trước hết nói mình lo cho bạn, hỏi bạn có đang an toàn không; khuyên gọi số cấp cứu, nhắn ngay người thân và đừng ở một mình. Không giảng giải, không nhắc cách thức.");
            if (t.Loai == Loai.YTe) sb.AppendLine("- Không chẩn đoán bệnh, không khuyên thuốc hay cách chữa. " + (t.NguyHiem ? "" : "Nói khi nào phải gọi cấp cứu: khó thở, đau ngực, ngất, co giật, chảy máu nhiều, sốt cao không hạ. ") + (noi is null ? "Kết bằng tối đa một câu hỏi về triệu chứng; không" : "Đã biết khách ở đâu nên không hỏi thêm triệu chứng; không") + " hứa gọi điện hay liên hệ giúp khách.");
            if (t.NuocNgoai && ds.Any(h => h.TenBanDia is not null)) sb.AppendLine("- Kèm tên bản địa của nơi đó để khách đưa cho lái xe.");
            sb.AppendLine("- Chỉ dùng tên, địa chỉ, số ở trên. Thiếu địa chỉ thì nói xem bản đồ ở cuối. Không nhắc địa điểm tham quan, món ăn, giá vé. Giọng bình tĩnh, quan tâm, không dùng biểu tượng cảm xúc.");
        }
        if (ds.Any(h => h.NuocDaiDien is not null))
            sb.AppendLine($"- Nhắc gọi hoặc xem trang chính thức trước khi tới đại sứ quán, lãnh sự quán (dữ liệu đối chiếu ngày {Ngay(ds[0].NgayKiemTra)}).");
        return sb.ToString().TrimEnd();
    }

    // ---------- Sau khi mô hình trả lời ----------
    private static readonly Regex SoNgan = new(@"(?<![\d.,/+\-])(\d{3,5})(?![\d.,/]*\d)", RegexOptions.Compiled);
    private static readonly Regex GanSo = new(@"(?:gọi|số|tổng đài|cấp cứu|cảnh sát|công an|cứu hỏa|đường dây)[^\d\n]{0,30}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Số khẩn cấp ngắn (3 đến 5 chữ số) trong câu trả lời mà dữ liệu không có.</summary>
    public static List<string> SoLa(string reply, string context)
    {
        var co = SoNgan.Matches(context).Select(m => m.Groups[1].Value).ToHashSet();
        return SoNgan.Matches(reply).Where(m => !co.Contains(m.Groups[1].Value) && GanSo.IsMatch(reply[Math.Max(0, m.Index - 50)..m.Index]))
            .Select(m => "số khẩn cấp " + m.Groups[1].Value).Distinct().ToList();
    }

    /// <summary>Bảo đảm câu trả lời có số gọi và nơi đến, kể cả khi mô hình bỏ sót.</summary>
    public static string BoSung(string reply, TravelSnapshot s, TinhHuong t)
    {
        if (!t.ChiHoTro) return reply;
        var so = s.SoKhanCaps.FirstOrDefault(x => x.QuocGia == (t.QuocGia ?? "Việt Nam"));
        if (t.NguyHiem && so is not null && !SoNgan.Matches(so.CapCuu).Any(m => Regex.IsMatch(reply, $@"(?<!\d){m.Value}(?!\d)")))
            reply = $"**Gọi ngay {so.CapCuu}** ({so.QuocGia}).\n\n" + reply;
        var bv = t.Loai == Loai.YTe ? BenhVien(s, t) : [];
        if (bv.Count > 0 && !bv.Any(h => NhacTen(reply, h)))
            reply += "\n\nNơi khám gần nhất trong dữ liệu:\n" + string.Join("\n", bv.Take(3).Select(h => $"- **{h.Ten}**" + (h.DiaChi is null ? "" : $", {h.DiaChi}")));
        return reply;
    }

    /// <summary>Câu trả lời soạn sẵn khi không gọi được mô hình: khách đang gặp nạn vẫn phải có số và nơi đến.</summary>
    public static string TraLoiSan(TravelSnapshot s, TinhHuong t)
    {
        var sb = new StringBuilder();
        var so = s.SoKhanCaps.FirstOrDefault(x => x.QuocGia == (t.QuocGia ?? "Việt Nam"));
        if (so is not null)
            sb.AppendLine(t.Loai == Loai.YTe ? $"{(t.NguyHiem ? "**Gọi ngay" : "**Cần cấp cứu thì gọi")} {so.CapCuu}** ({so.QuocGia})." : $"Số khẩn cấp ở {so.QuocGia}: {So(so)}");
        if (t.NuocNgoai || t.QuocGia is null && t.Loai != Loai.YTe) sb.AppendLine($"Tổng đài bảo hộ công dân Việt Nam ở nước ngoài: {BaoHoCongDan} hoặc {BaoHoCongDan2}.");
        var ds = DaDua(s, t).Take(6).ToList();
        if (ds.Count > 0)
        {
            sb.AppendLine($"\nNơi có thể đến{(t.Noi.Count > 0 ? " ở " + (t.Khu?.Noi.TenDayDu ?? string.Join(", ", t.Noi.Select(d => d.Ten))) : "")}:");
            foreach (var h in ds) sb.AppendLine($"- **{h.Ten}**" + (h.DiaChi is null ? "" : $", {h.DiaChi}") + (h.DienThoai is null ? "" : $", điện thoại {h.DienThoai}"));
        }
        sb.AppendLine(t.Noi.Count == 0 || t.NoiTuCauTruoc ? "\nBạn đang ở tỉnh, thành phố nào? Nhắn mình để mình tìm nơi gần bạn." : "\nNhờ lễ tân nơi ở hoặc người bên cạnh giúp bạn đi cùng nhé.");
        return sb.ToString().TrimEnd();
    }

    private static bool NhacTen(string reply, HoTro h)
    {
        var norm = TextUtil.Normalize(reply);
        var ten = TextUtil.Normalize(Regex.Replace(h.Ten, @"\s*\(.*?\)", "")).Trim();
        // "Tổng Lãnh sự quán Hoa Kỳ, số 4 Lê Duẩn": gọi tên khác nhưng đúng địa chỉ
        if (h.DiaChi is { Length: > 7 } dc && !dc.StartsWith("gần ") && dc.Any(char.IsDigit) && TextUtil.HasPhrase(norm, TextUtil.Normalize(dc).Trim())) return true;
        return TextUtil.HasPhrase(norm, ten) || h.TenBanDia is not null && reply.Contains(h.TenBanDia, StringComparison.OrdinalIgnoreCase)
            || h.Loai == "benh_vien" && ten.StartsWith("benh vien ") && ten.Length > 15 && TextUtil.HasPhrase(norm, ten["benh vien ".Length..]);
    }

    /// <summary>In đậm tên nơi ở chỗ nhắc đầu tiên để giao diện gắn link Google Maps vào tên, kể cả khi mô hình in đậm luôn dấu hai chấm.</summary>
    private static string InDamTen(string reply, string ten)
    {
        var t = Regex.Escape(ten);
        if (reply.Contains($"**{ten}**")) return reply;
        var dam = new Regex($@"\*\*{t}(\s*[:,])\*\*", RegexOptions.IgnoreCase);
        if (dam.IsMatch(reply)) return dam.Replace(reply, $"**{ten}**$1", 1);
        // Không đụng vào tên nằm trong một cụm in đậm dài hơn
        return new Regex($@"(?<=^(?:[^*\n]|\*\*[^*\n]*\*\*)*)(?<![\p{{L}}\d*]){t}(?![\p{{L}}\d*])", RegexOptions.IgnoreCase | RegexOptions.Multiline).Replace(reply, $"**{ten}**", 1);
    }

    /// <summary>Liên kết bản đồ cho những nơi được nhắc tên và một dòng ghi nguồn.</summary>
    public static (string Text, List<SourceLink> Links) GhiNguon(string reply, TravelSnapshot s, TinhHuong t)
    {
        var nhac = DaDua(s, t).Where(h => NhacTen(reply, h)).ToList();
        foreach (var h in nhac.OrderByDescending(h => h.Ten.Length)) reply = InDamTen(reply, GoogleMaps.BoNgoac(h.Ten));
        var links = nhac.Take(6).Select(h => GoogleMaps.NutHoTro(h, s) is var nut && reply.Contains($"**{h.Ten}**") ? nut with { Label = h.Ten } : nut).ToList();
        if (t.Khu is { } k) links.Add(t.ChiCongAn || t.Loai is Loai.AnNinh or Loai.GiayTo ? GoogleMaps.Nut($"Công an gần {k.Noi.TenGoi}", $"công an phường gần {k.Noi.TenDayDu}") : GoogleMaps.Nut($"Bệnh viện gần {k.Noi.TenGoi}", $"bệnh viện gần {k.Noi.TenDayDu}"));
        if (t.ChiHoTro && !t.ChiHoi) links.Add(GoogleMaps.QuanhDay(t.Loai == Loai.YTe ? "benh_vien" : "cong_an", t.NuocNgoai));
        else if (t.ChiCongAn) links.Add(GoogleMaps.QuanhDay("cong_an", t.NuocNgoai));
        if (nhac.Any(h => h.NguonId is 7 or 8)) links.Add(new SourceLink("OpenStreetMap", "https://www.openstreetmap.org/copyright", "ODbL 1.0", "https://opendatacommons.org/licenses/odbl/1-0/"));
        var so = s.SoKhanCaps.FirstOrDefault(x => x.QuocGia == (t.QuocGia ?? "Việt Nam"));
        if (so is not null && SoNgan.Matches($"{so.CapCuu} {so.CanhSat}").Any(m => Regex.IsMatch(reply, $@"(?<!\d){m.Value}(?!\d)")))
            links.Add(new SourceLink($"Số khẩn cấp: {so.QuocGia}", so.NguonUrl, so.NguonUrl.Contains("gov.uk") ? "GOV.UK, OGL 3.0" : "báo chí", so.NguonUrl.Contains("gov.uk") ? "https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/" : so.NguonUrl));
        var ngay = Ngay(so?.NgayKiemTra ?? s.SoKhanCaps[0].NgayKiemTra);
        var dong = nhac.Any(h => h.NguonId is 7 or 8) ? $"Nguồn: địa chỉ, bản đồ © các cộng tác viên OpenStreetMap (ODbL){(nhac.Any(h => h.NguonId == 7) ? ", Wikidata" : "")}; lấy ngày {ngay}."
            : nhac.Count > 0 ? $"Nguồn: danh bạ cơ quan đại diện, đối chiếu ngày {ngay}; hãy gọi xác nhận trước khi đến." : null;
        return (dong is null ? reply : reply + "\n\n" + dong, links);
    }
}
