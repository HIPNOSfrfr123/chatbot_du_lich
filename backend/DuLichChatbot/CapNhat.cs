using System.Text.Json;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

public sealed record MucCapNhat(string PhienBan, string Ngay, List<string> DiemMoi);
/// <summary>File phien-ban.json đính kèm mỗi bản phát hành trên GitHub (dong_goi.py tạo ra từ cap_nhat.json).</summary>
public sealed record BanPhatHanh(double DungLuongMB, string? TrangTai, List<MucCapNhat> LichSu);

/// <summary>
/// Bản Windows mới nhất là bản nào? Đọc từ bản phát hành mới nhất trên GitHub, nên phát hành bản Windows mới không cần dựng lại trang web.
/// Chỉ tải file về đọc, không gửi thông tin gì của người dùng. Không có mạng thì bỏ qua, chatbot vẫn chạy.
/// </summary>
public sealed class CapNhat
{
    private const string Goc = "https://github.com/HIPNOSfrfr123/chatbot_du_lich/releases/latest/download/";
    public const string FileTai = Goc + "Travelowkey-win-x64.zip";
    public const string TrangTaiMacDinh = "https://tro-ly-du-lich.onrender.com/tai-ve";
    public static readonly string HienTai = Regex.Match(AppInfo.Version, @"\d+(\.\d+)+").Value;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan GiuKhiDuoc = TimeSpan.FromMinutes(30), GiuKhiLoi = TimeSpan.FromMinutes(2);
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _khoa = new(1, 1);
    private BanPhatHanh? _ban;
    private DateTime _hetHan = DateTime.MinValue;

    public CapNhat(HttpClient http) => _http = http;

    public async Task<BanPhatHanh?> MoiNhatAsync()
    {
        await _khoa.WaitAsync();
        try
        {
            if (DateTime.UtcNow < _hetHan) return _ban;
            try
            {
                var url = Environment.GetEnvironmentVariable("CAP_NHAT_URL") is { Length: > 0 } u ? u : Goc + "phien-ban.json";
                _ban = Doc(await _http.GetStringAsync(url)) ?? _ban;
                _hetHan = DateTime.UtcNow + GiuKhiDuoc;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or UriFormatException)
            {
                _hetHan = DateTime.UtcNow + GiuKhiLoi;     // giữ kết quả cũ (nếu có), lát nữa thử lại
            }
            return _ban;
        }
        finally { _khoa.Release(); }
    }

    /// <summary>Null nếu nội dung không đúng dạng.</summary>
    public static BanPhatHanh? Doc(string json)
    {
        try
        {
            var b = JsonSerializer.Deserialize<BanPhatHanh>(json, Json);
            if (b?.LichSu is not { Count: > 0 } || b.LichSu.Any(m => !Version.TryParse(m.PhienBan, out _) || m.DiemMoi is null)) return null;
            return b.TrangTai is { } t && !(Uri.TryCreate(t, UriKind.Absolute, out var u) && u.Scheme == "https") ? b with { TrangTai = null } : b;
        }
        catch (JsonException) { return null; }
    }

    public static bool MoiHon(string a, string b) => Version.TryParse(a, out var x) && Version.TryParse(b, out var y) && x > y;
}
