using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace DuLichChatbot;

/// <summary>
/// Bản đóng gói để gửi người khác (dong_goi.py dựng với -p:GoiChiaSe=true): bấm đúp là chạy, không cần cài .NET.
/// Chương trình và dữ liệu du lịch nằm cạnh file chạy. Key và lịch sử trò chuyện nằm ở thư mục riêng của người dùng (%LOCALAPPDATA%\ChatbotDuLich),
/// nên đổi sang bản mới không phải nhập lại. Lần đầu hỏi API key Gemini của người dùng và thử key trước khi lưu.
/// </summary>
public static class GoiChiaSe
{
#if GOI_CHIA_SE
    public static readonly bool Bat = true;
#else
    public static readonly bool Bat = false;
#endif

    private const string TrangLayKey = "https://aistudio.google.com/apikey";
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai";
    private const string MoHinh = "gemini-3.5-flash-lite";
    private const string MoHinhDuPhong = "gemini-3.1-flash-lite";

    public static string ThuMuc => AppContext.BaseDirectory;
    /// <summary>Thư mục của người dùng, dùng chung cho mọi phiên bản. Không đổi tên thư mục này khi đổi tên chatbot, nếu không người dùng mất key và lịch sử. Máy không có thì dùng thư mục chương trình.</summary>
    public static readonly string ThuMucRieng =
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create) is { Length: > 0 } d
            ? Path.Combine(d, "ChatbotDuLich") : AppContext.BaseDirectory;
    private static string FileCauHinh => Path.Combine(ThuMucRieng, "cau-hinh.txt");
    private static string FileLichSu => Path.Combine(ThuMucRieng, "data", "lich_su.db");

    /// <summary>Bản 2.2.0 để key và lịch sử cạnh file chạy: nếu giải nén bản mới đè lên thư mục cũ thì chuyển sang thư mục riêng.</summary>
    private static void ChuyenTuBanCu()
    {
        foreach (var (cu, moi) in new[] { (Path.Combine(ThuMuc, "cau-hinh.txt"), FileCauHinh), (Path.Combine(ThuMuc, "data", "lich_su.db"), FileLichSu) })
            try
            {
                if (!File.Exists(cu) || File.Exists(moi) || Path.GetFullPath(cu) == Path.GetFullPath(moi)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(moi)!);
                File.Move(cu, moi);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Console.WriteLine("Không chuyển được file cũ: " + ex.Message); }
    }

    /// <summary>Chuẩn bị cấu hình. Trả về false nếu không chạy tiếp được (đã in lý do).</summary>
    public static async Task<bool> ChuanBiAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        try { Console.Title = "Travelowkey"; } catch (Exception ex) when (ex is IOException or PlatformNotSupportedException) { }

        // Mở file chạy ngay trong cửa sổ xem file nén thì chỉ có mình nó, thiếu dữ liệu bên cạnh
        if (!File.Exists(Path.Combine(ThuMuc, "du_lich.db")) || !Directory.Exists(Path.Combine(ThuMuc, "wwwroot")))
        {
            Console.WriteLine("Thiếu file đi kèm. Hãy bấm chuột phải vào file nén, chọn Extract All (Giải nén tất cả), rồi chạy lại trong thư mục vừa giải nén.");
            return false;
        }

        ChuyenTuBanCu();
        // Bản 2.4.0 trở về trước ghi cả tên mô hình mặc định lúc đó vào file cấu hình; bỏ qua để người dùng cũ cũng chuyển sang mô hình mới
        var moHinhTuDat = Environment.GetEnvironmentVariable("LLM_MODEL");
        DotEnv.Load(FileCauHinh);
        if (string.IsNullOrWhiteSpace(moHinhTuDat) && Environment.GetEnvironmentVariable("LLM_MODEL") == MoHinhDuPhong) Environment.SetEnvironmentVariable("LLM_MODEL", null);
        MacDinh("DB_PATH", "du_lich.db");
        MacDinh("HISTORY_DB_PATH", FileLichSu);
        MacDinh("LLM_BASE_URL", BaseUrl);
        MacDinh("LLM_MODEL", MoHinh);
        MacDinh("LLM_FALLBACK_MODELS", MoHinhDuPhong);
        MacDinh("LLM_TEMPERATURE", "0.4");
        MacDinh("LLM_TIMEOUT_SECONDS", "60");
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LLM_API_KEY")) && !await HoiKeyAsync()) return false;
        Environment.SetEnvironmentVariable("ASPNETCORE_URLS", $"http://localhost:{CongTrong()}");
        return true;
    }

    private static void MacDinh(string ten, string giaTri)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ten))) Environment.SetEnvironmentVariable(ten, giaTri);
    }

    private static async Task<bool> HoiKeyAsync()
    {
        Console.WriteLine("""
            TRAVELOWKEY: cài đặt lần đầu

            Chatbot cần một API key Gemini của chính bạn (miễn phí):
              1. Mở trang https://aistudio.google.com/apikey và đăng nhập Google.
              2. Bấm Create API key, rồi chép key.
              3. Quay lại cửa sổ này, bấm chuột phải để dán, rồi nhấn Enter.

            Key chỉ lưu trên máy bạn, những lần sau và các bản mới không phải nhập lại.
            """);
        Console.Write("\nNhấn Enter để mở trang lấy key, hoặc dán key luôn nếu đã có: ");
        var key = Console.ReadLine();
        if (key is null) return false;
        if (key.Trim().Length == 0) { MoTrang(TrangLayKey); }
        while (true)
        {
            if (key.Trim().Length == 0)
            {
                Console.Write("\nDán API key vào đây rồi nhấn Enter: ");
                key = Console.ReadLine();
                if (key is null) return false;
                if (key.Trim().Length == 0) continue;
            }
            key = key.Trim().Trim('"', '\'');
            if (key.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c > 126))
            {
                Console.WriteLine("Key không được có khoảng trắng hoặc chữ có dấu. Hãy chép lại.");
                key = "";
                continue;
            }
            Console.WriteLine("Đang thử key...");
            var loi = await ThuKeyAsync(key);
            if (loi is null) break;
            Console.WriteLine(loi);
            key = "";
        }
        Directory.CreateDirectory(ThuMucRieng);
        File.WriteAllText(FileCauHinh,
            "# Cài đặt của Travelowkey. Xóa file này nếu muốn nhập lại key. Không gửi file này cho người khác.\n" +
            $"LLM_API_KEY={key}\n", new UTF8Encoding(false));
        Environment.SetEnvironmentVariable("LLM_API_KEY", key);
        Console.WriteLine($"Key dùng được, đã lưu tại {FileCauHinh}\n");
        return true;
    }

    /// <summary>Gọi thử một câu ngắn. Null: dùng được (hết lượt hoặc quá tải vẫn là key đúng).</summary>
    private static async Task<string?> ThuKeyAsync(string key)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            using var req = new HttpRequestMessage(HttpMethod.Post, Environment.GetEnvironmentVariable("LLM_BASE_URL")!.TrimEnd('/') + "/chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    model = Environment.GetEnvironmentVariable("LLM_MODEL"),
                    messages = new[] { new { role = "user", content = "Chào" } },
                    max_tokens = 20
                }), Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            using var res = await http.SendAsync(req);
            return (int)res.StatusCode switch
            {
                >= 200 and < 300 or 429 or >= 500 => null,
                400 or 401 or 403 => "Gemini không nhận key này. Hãy kiểm tra đã chép đủ key chưa, hoặc tạo key mới.",
                var ma => $"Gemini báo lỗi {ma}. Hãy thử lại hoặc tạo key mới."
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return "Không kết nối được tới Gemini. Hãy kiểm tra mạng rồi dán lại key.";
        }
    }

    /// <summary>Cổng 5080, hoặc cổng trống bất kỳ nếu 5080 đang được dùng (kể cả khi mở chatbot hai lần).</summary>
    private static int CongTrong()
    {
        foreach (var cong in new[] { 5080, 5081, 5082, 0 })
            try
            {
                using var l = new TcpListener(IPAddress.Loopback, cong) { ExclusiveAddressUse = true };
                l.Start();
                return ((IPEndPoint)l.LocalEndpoint).Port;
            }
            catch (SocketException) { }
        return 5080;
    }

    public static void DaChay(string url)
    {
        Console.WriteLine($"\nTravelowkey đang chạy tại {url}\nTrình duyệt sẽ tự mở. Nếu không, hãy chép địa chỉ trên vào trình duyệt.\nGiữ cửa sổ này mở khi đang dùng. Đóng cửa sổ để tắt chatbot.");
        MoTrang(url);
    }

    private static void MoTrang(string url)
    {
        if (!OperatingSystem.IsWindows()) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    /// <summary>Giữ cửa sổ lại để người dùng đọc được lỗi.</summary>
    public static int Dung(int ma)
    {
        if (Bat && ma != 0) { Console.WriteLine("\nNhấn Enter để đóng cửa sổ."); Console.ReadLine(); }
        return ma;
    }
}
