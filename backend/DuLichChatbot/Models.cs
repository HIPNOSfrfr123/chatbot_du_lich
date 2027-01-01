namespace DuLichChatbot;

// ----- Dữ liệu đọc từ CSDL (02_Data_DuLich/du_lich.db) -----
public record DiemDen(int Id, string Ma, string Ten, string QuocGia, string Vung, string PhamVi, string LoaiHinh,
    string MoTa, string KhiHau, int NgayTu, int NgayDen, int ChiPhi, string DiChuyen, string? LuuY,
    string? NguonUrl = null, string? GiayPhep = null,   // nguồn giấy phép mở (Wikivoyage, CC BY-SA) cần ghi công
    int NguonId = 1);   // 1 nhóm tự biên soạn, 2 phỏng dịch Wikivoyage, 3 listings 12/2026, 4 Wikivoyage tiếng Việt, 5 listings 2016

public record DiaDiem(int Id, int DiemDenId, string Ten, string Loai, string KhuVuc, string MoTa, double Gio,
    string Buoi, int UuTien, bool NgoaiThanh, string? LuuY,
    int NguonId = 1, string? NguonUrl = null);   // nguồn riêng của địa điểm (bổ sung 12/2026 có thể khác nguồn điểm đến)

public record MonAn(int Id, int DiemDenId, string Ten, string Loai, string MoTa, string? NoiAn);

public record LuuTru(int Id, int DiemDenId, string KhuVuc, string LoaiHinh, string PhuHop, int MucGia, string MoTa);

public record ThangDuLich(int DiemDenId, int Thang, int MucDo, string? GhiChu);

public record TenGoiKhac(string CachGoi, int DiemDenId);

public record TaiLieu(int Id, int? DiemDenId, string Loai, string TieuDe, string NoiDung);

/// <summary>Một trong 34 tỉnh, thành phố sau sáp nhập 01/07/2025. GomTinhCu: các tỉnh cũ gộp thêm.</summary>
public record TinhThanh(int Id, string Ten, bool LaThanhPho, IReadOnlyList<string> GomTinhCu, string Vung, string DacDiem,
    string KhiHau, string DiemNoiBat, string MonNenThu, IReadOnlyList<int> DiemDenIds);

public record VungKhiHau(string Ten, string KhiHau, string ThoiDiem);

/// <summary>Cơ sở tham khảo từ Wikivoyage listings bản 12/2026 (nhà hàng, khách sạn, bar, cửa hàng, tour, lặn, spa...).</summary>
public record CoSo(int Id, int DiemDenId, string Loai, string Ten, string? KhuVuc, string? DiaChi, string? ChiDuong,
    string? DienThoai, string? GioMoCua, string? Gia, string? Website, string? MoTa, string? NgayCapNhat, string NguonUrl, int NguonId = 3);

/// <summary>Số gọi khẩn cấp của một quốc gia.</summary>
public record SoKhanCap(string QuocGia, string CanhSat, string CapCuu, string CuuHoa, string? CanhSatDuLich, string? GhiChu, string NgayKiemTra, string NguonUrl);

/// <summary>Bệnh viện, công an, đại sứ quán, lãnh sự quán. NuocDaiDien chỉ có ở cơ quan đại diện. KhoangCach: km đường chim bay tới điểm đến.</summary>
public record HoTro(int Id, string Loai, int? DiemDenId, string QuocGia, string? NuocDaiDien, string Ten, string? TenBanDia, string? DiaChi, string? DienThoai,
    string? Website, double? ViDo, double? KinhDo, double? KhoangCach, string NgayKiemTra, int NguonId, string NguonUrl);

public record TravelSnapshot(
    IReadOnlyList<DiemDen> DiemDens, IReadOnlyList<DiaDiem> DiaDiems, IReadOnlyList<MonAn> MonAns,
    IReadOnlyList<LuuTru> LuuTrus, IReadOnlyList<ThangDuLich> Thangs, IReadOnlyList<TenGoiKhac> TenGois,
    IReadOnlyList<TaiLieu> TaiLieus, IReadOnlyList<CoSo> CoSos)
{
    public IReadOnlyList<TinhThanh> TinhThanhs { get; init; } = [];
    public IReadOnlyList<VungKhiHau> VungKhiHaus { get; init; } = [];
    public IReadOnlyList<SoKhanCap> SoKhanCaps { get; init; } = [];
    public IReadOnlyList<HoTro> HoTros { get; init; } = [];
    /// <summary>Tọa độ gần đúng của điểm đến trong nước (mã điểm đến → vĩ độ, kinh độ).</summary>
    public IReadOnlyDictionary<int, (double Lat, double Lon)> ToaDo { get; init; } = new Dictionary<int, (double, double)>();
}

// ----- API -----
public record ChatRequest(string? Message, string? SessionToken);

/// <summary>Token và chi phí ước tính (USD) của lượt này và cả phiên.</summary>
public record UsageInfo(int PromptTokens, int CompletionTokens, decimal CostUsd,
    int SessionTokens, decimal SessionCostUsd, bool PriceConfigured, decimal? UsdToVnd);

/// <summary>Một nguồn được ghi công trong câu trả lời (giao diện hiển thị thành link).</summary>
public record SourceLink(string Label, string Url, string License, string LicenseUrl)
{
    /// <summary>Có giá trị: đây là nút Google Maps, nội dung là chữ đưa vào ô tìm kiếm (giao diện dùng để ghép đường đi trong ngày).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? BanDo { get; init; }
}

public record ChatResponse(string Reply, string SessionToken, bool Answered, UsageInfo? Usage = null,
    IReadOnlyList<SourceLink>? Sources = null, NutXuat? Xuat = null, bool Loi = false);

public record UsageSummary(int Calls, long Tokens, decimal CostUsd, int TodayCalls, long TodayTokens, decimal TodayCostUsd);

public sealed class ChatInputException : Exception
{
    public ChatInputException(string message) : base(message) { }
}
