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

/// <summary>Cơ sở tham khảo từ Wikivoyage listings bản 12/2026 (nhà hàng, khách sạn, bar, cửa hàng, tour, lặn, spa...).</summary>
public record CoSo(int Id, int DiemDenId, string Loai, string Ten, string? KhuVuc, string? DiaChi, string? ChiDuong,
    string? DienThoai, string? GioMoCua, string? Gia, string? Website, string? MoTa, string? NgayCapNhat, string NguonUrl, int NguonId = 3);

public record TravelSnapshot(
    IReadOnlyList<DiemDen> DiemDens, IReadOnlyList<DiaDiem> DiaDiems, IReadOnlyList<MonAn> MonAns,
    IReadOnlyList<LuuTru> LuuTrus, IReadOnlyList<ThangDuLich> Thangs, IReadOnlyList<TenGoiKhac> TenGois,
    IReadOnlyList<TaiLieu> TaiLieus, IReadOnlyList<CoSo> CoSos);

// ----- API -----
public record ChatRequest(string? Message, string? SessionToken);

/// <summary>Token và chi phí ước tính (USD) của lượt này và cả phiên.</summary>
public record UsageInfo(int PromptTokens, int CompletionTokens, decimal CostUsd,
    int SessionTokens, decimal SessionCostUsd, bool PriceConfigured, decimal? UsdToVnd);

/// <summary>Một nguồn được ghi công trong câu trả lời (giao diện hiển thị thành link).</summary>
public record SourceLink(string Label, string Url, string License, string LicenseUrl);

public record ChatResponse(string Reply, string SessionToken, bool Answered, UsageInfo? Usage = null,
    IReadOnlyList<SourceLink>? Sources = null);

public record UsageSummary(int Calls, long Tokens, decimal CostUsd, int TodayCalls, long TodayTokens, decimal TodayCostUsd);

public sealed class ChatInputException : Exception
{
    public ChatInputException(string message) : base(message) { }
}
