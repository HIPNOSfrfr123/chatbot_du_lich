using System.Threading.RateLimiting;
using DuLichChatbot;

// 1) Cấu hình: đọc .env (nếu có) rồi đọc biến môi trường. API key không bao giờ gửi xuống trình duyệt.
// Bản đóng gói (GoiChiaSe) lấy mọi file cạnh file chạy và hỏi key ở lần đầu.
var contentRoot = GoiChiaSe.Bat ? GoiChiaSe.ThuMuc : Directory.GetCurrentDirectory();
if (GoiChiaSe.Bat && !await GoiChiaSe.ChuanBiAsync()) return GoiChiaSe.Dung(1);
DotEnv.Load(Path.Combine(contentRoot, ".env"));

// Kiểm thử module (không cần API key): dotnet run -- --self-test
if (args.Length > 0 && args[0] == "--self-test")
{
    var testDb = Path.GetFullPath(Environment.GetEnvironmentVariable("DB_PATH") is { Length: > 0 } p ? p : "../../02_Data_DuLich/du_lich.db", contentRoot);
    if (!File.Exists(testDb)) { Console.Error.WriteLine($"Không thấy CSDL: {testDb}"); return 1; }
    if (args.Length > 2 && args[1] == "--dump-itineraries")
        return SelfTest.DumpItineraries(new SqliteTravelRepository(testDb).GetSnapshot(), args[2]);
    return SelfTest.Run(new SqliteTravelRepository(testDb).GetSnapshot());
}

// Xem dữ liệu chatbot truy xuất cho một câu hỏi (không cần API key, không gọi mô hình). Nhiều câu: các câu nối tiếp trong cùng cuộc trò chuyện.
// dotnet run -- --xem-ngu-canh "Lịch trình 3 ngày ở Huế" "Tháng 10 thì sao?"
if (args.Length > 1 && args[0] == "--xem-ngu-canh")
{
    var snap = new SqliteTravelRepository(Path.GetFullPath(Environment.GetEnvironmentVariable("DB_PATH") ?? "../../02_Data_DuLich/du_lich.db", contentRoot)).GetSnapshot();
    var truoc = new List<string>();
    foreach (var cau in args.Skip(1))
    {
        var ctx = ChatService.NguCanh(snap, cau, truoc, truoc, DateTime.UtcNow.AddHours(7)).Context;
        Console.WriteLine($"===== {cau} ({ctx.Length} ký tự)\n{ctx}\n");
        truoc.Insert(0, cau);
    }
    return 0;
}

AppSettings settings;
try
{
    settings = AppSettings.Load(contentRoot);
}
catch (Exception ex) when (ex is InvalidOperationException or FormatException)
{
    Console.Error.WriteLine("Lỗi cấu hình: " + ex.Message);
    return GoiChiaSe.Dung(1);
}

if (!File.Exists(settings.DbPath))
{
    Console.Error.WriteLine($"Không thấy CSDL: {settings.DbPath}. Hãy chạy 'python build_db.py' trong 02_Data_DuLich hoặc sửa DB_PATH trong .env.");
    return GoiChiaSe.Dung(1);
}
Console.WriteLine($"DuLichChatbot {AppInfo.Version} | prompt: {Path.GetFileName(settings.PromptPath)} | CSDL: {settings.DbPath}");
if (Path.GetFileName(settings.PromptPath) is "system_prompt_v1.md" or "system_prompt_v2.md" or "system_prompt_v3.md")
    Console.WriteLine("Lưu ý: .env đang trỏ tới prompt cũ. Bản này viết cho prompt v4, hãy sửa PROMPT_PATH=../../prompts/system_prompt_v4.md");
if (!File.Exists(settings.PromptPath))
{
    Console.Error.WriteLine($"Không thấy system prompt: {settings.PromptPath}");
    return GoiChiaSe.Dung(1);
}

// 2) Dịch vụ
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = contentRoot });
builder.WebHost.UseUrls(WebCongKhai.Cong is { } cong ? $"http://0.0.0.0:{cong}" : Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5080");
if (GoiChiaSe.Bat) builder.Logging.SetMinimumLevel(LogLevel.Warning).AddFilter("Microsoft", LogLevel.Critical);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 16 * 1024);

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton<ITravelRepository>(_ => new SqliteTravelRepository(settings.DbPath));
builder.Services.AddSingleton(_ =>
{
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 256 * 1024 };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Travelowkey/" + CapNhat.HienTai);
    return new CapNhat(http);
});
builder.Services.AddSingleton<Func<DateTime>>(_ =>
    settings.NowOverride is { } fixedNow ? () => fixedNow : () => DateTime.UtcNow.AddHours(7)); // giờ Việt Nam (UTC+7)
builder.Services.AddSingleton<ILlmClient>(sp => new OpenAiCompatibleClient(
    new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
    {
        Timeout = Timeout.InfiniteTimeSpan // thời gian chờ do OpenAiCompatibleClient tự quản lý từng lần gọi
    },
    settings,
    sp.GetRequiredService<ILogger<OpenAiCompatibleClient>>()));
builder.Services.AddSingleton(_ => new ChatHistory(settings.HistoryDbPath));
builder.Services.AddSingleton<ChatService>();

// Giới hạn số câu hỏi để không tốn hết lượt gọi API (xem WebCongKhai.cs)
builder.Services.AddRateLimiter(WebCongKhai.GioiHan);

var app = builder.Build();

// Thí nghiệm tối ưu v0..v6 trên 30 câu baseline: dotnet run -- --thuc-nghiem [--phien-ban v0,v1] [--lan 3] [--khong-goi-mo-hinh]
if (args.Length > 0 && args[0] == "--thuc-nghiem")
{
    string? Doi(string ten) { var i = Array.IndexOf(args, ten); return i > 0 && i + 1 < args.Length ? args[i + 1] : null; }
    var chon = Doi("--phien-ban")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet();
    if (chon is not null && chon.Except(ThucNghiem.TatCa.Select(v => v.Ten)).FirstOrDefault() is { } la) { Console.Error.WriteLine($"Không có phiên bản '{la}'."); return 1; }
    if (!int.TryParse(Doi("--lan") ?? "3", out var soLan) || soLan is < 1 or > 5) { Console.Error.WriteLine("--lan nhận số từ 1 đến 5."); return 1; }
    // log.csv đang có là kết quả của bản v1.10.0 (dữ liệu và bộ tìm kiếm cũ). Chạy tiếp bằng bản này sẽ trộn hai bản số liệu trong cùng một bảng.
    if (Doi("--ra") is null)
    {
        Console.Error.WriteLine("Dữ liệu và bộ tìm kiếm của bản này khác v1.10.0, nên không ghi nối vào tests/thuc_nghiem/log.csv.");
        Console.Error.WriteLine("Muốn chạy tiếp thí nghiệm của báo cáo: dùng thư mục v1.10.0 cũ. Muốn chạy thí nghiệm mới trên bản này: thêm --ra <thư mục mới>.");
        return 1;
    }
    var thuMuc = Path.GetFullPath("../../tests/thuc_nghiem", contentRoot);
    ILlmClient TaoLlm(int maxToken) => new OpenAiCompatibleClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan },
        settings with { Temperature = 0, MaxTokens = maxToken, FallbackModels = [] }, app.Services.GetRequiredService<ILogger<OpenAiCompatibleClient>>());
    var nghi = int.TryParse(Environment.GetEnvironmentVariable("TEST_DELAY_MS"), out var ms) ? ms : 4000;
    Console.WriteLine($"Mô hình: {settings.Model}, temperature 0, {soLan} lần, nghỉ {nghi} ms giữa các lần gọi (TEST_DELAY_MS).");
    return await ThucNghiem.RunAsync(app.Services.GetRequiredService<ITravelRepository>().GetSnapshot(), args.Contains("--khong-goi-mo-hinh") ? null : TaoLlm,
        Path.Combine(thuMuc, "testset_v1.json"), Doi("--ra") is { } ra ? Path.GetFullPath(ra, contentRoot) : thuMuc, Path.Combine(AppContext.BaseDirectory, "prompts"), chon, soLan, nghi);
}

// 3) Chế độ chạy bộ test: dotnet run -- --run-tests <input.csv> <output.csv>
if (args.Length > 0 && args[0] == "--run-tests")
{
    if (args.Length < 3)
    {
        Console.Error.WriteLine("Cú pháp: dotnet run -- --run-tests <input.csv> <output.csv> [--only 1,2,3] [--mode plain|rag]");
        return 1;
    }
    IReadOnlySet<string>? only = null;
    var oi = Array.IndexOf(args, "--only");
    if (oi > 0 && oi + 1 < args.Length)
        only = args[oi + 1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet();
    // So sánh trong báo cáo: --mode plain (mô hình gốc, không dữ liệu), --mode rag (chỉ BM25). Không ghi thì chạy hệ thống đầy đủ.
    var chat = app.Services.GetRequiredService<ChatService>();
    var mi = Array.IndexOf(args, "--mode");
    if (mi > 0)
    {
        if (mi + 1 >= args.Length || !Enum.TryParse<ChatService.AnswerMode>(args[mi + 1], true, out var mode))
        {
            Console.Error.WriteLine("--mode chỉ nhận plain, rag hoặc full.");
            return 1;
        }
        chat.Mode = mode;
        Console.WriteLine(mode switch { ChatService.AnswerMode.Plain => "Chế độ: mô hình gốc, không dữ liệu.", ChatService.AnswerMode.Rag => "Chế độ: chỉ RAG (BM25).", _ => "Chế độ: đầy đủ." });
    }
    return await TestRunner.RunAsync(chat, args[1], args[2], only);
}

// 4) Middleware, endpoint
WebCongKhai.DungProxy(app);
app.UseExceptionHandler(errorApp => errorApp.Run(async ctx =>
{
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await ctx.Response.WriteAsJsonAsync(new { error = "Hệ thống đang gặp sự cố, vui lòng thử lại sau." });
}));

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'";
    await next();
});

app.UseRateLimiter();
app.UseDefaultFiles();
// Trình duyệt phải hỏi lại máy chủ trước khi dùng bản đã lưu, để giao diện mới hiện ngay sau khi cập nhật (phông chữ thì không đổi)
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
        c.Context.Request.Path.StartsWithSegments("/fonts") ? "public, max-age=2592000" : "no-cache"
});

// Trang tải bản Windows và thông tin bản mới nhất. Chỉ bản đóng gói mới được gợi ý cập nhật (coBanMoi), trang web thì luôn là bản mới.
app.MapGet("/tai-ve", (IWebHostEnvironment env) => Results.File(Path.Combine(env.WebRootPath, "tai-ve.html"), "text/html; charset=utf-8"));
app.MapGet("/gioi-thieu", () => Results.Redirect("/tai-ve#lich-su"));
app.MapGet("/api/phien-ban", async (CapNhat pb, HttpContext ctx) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    var ban = await pb.MoiNhatAsync();
    var moi = ban?.LichSu[0];
    return Results.Ok(new
    {
        hienTai = CapNhat.HienTai,
        banWindows = GoiChiaSe.Bat,
        coBanMoi = GoiChiaSe.Bat && moi is not null && CapNhat.MoiHon(moi.PhienBan, CapNhat.HienTai),
        moiNhat = moi?.PhienBan,
        dungLuongMB = ban?.DungLuongMB,
        lichSu = ban?.LichSu,
        trangTai = ban?.TrangTai ?? CapNhat.TrangTaiMacDinh,
        fileTai = CapNhat.FileTai
    });
});

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", version = AppInfo.Version, web = WebCongKhai.Bat }));

// Thống kê token và chi phí ước tính (toàn bộ và hôm nay): chỉ quản trị viên, gửi header X-Admin-Token đúng ADMIN_TOKEN trong .env.
// ADMIN_TOKEN để trống (hoặc ngắn hơn 16 ký tự) thì endpoint bị tắt.
app.MapGet("/api/usage", (HttpRequest http, ITravelRepository repo, Func<DateTime> now) =>
{
    if (settings.AdminToken is null) return Results.NotFound();
    var given = http.Headers["X-Admin-Token"].ToString();
    var ok = System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
        System.Text.Encoding.UTF8.GetBytes(given), System.Text.Encoding.UTF8.GetBytes(settings.AdminToken));
    if (!ok) return Results.Unauthorized();
    return Results.Ok(new
    {
        summary = repo.GetUsageSummary(now()),
        priceConfigured = settings.PriceInputPer1M > 0 || settings.PriceOutputPer1M > 0,
        usdToVnd = settings.UsdToVnd,
        model = settings.Model
    });
});

// Lịch sử trò chuyện: mỗi trình duyệt nhận một mã ngẫu nhiên trong cookie, chỉ xem và xóa được lịch sử của mình.
// HttpOnly: mã JavaScript không đọc được; SameSite=Strict: trang web khác không gửi kèm được.
string ClientId(HttpContext ctx)
{
    const string name = "dulich_khach";
    if (ctx.Request.Cookies.TryGetValue(name, out var id) && id.Length == 32 && id.All(char.IsAsciiHexDigitLower)) return id;
    id = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
    ctx.Response.Cookies.Append(name, id, new CookieOptions
    {
        HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = ctx.Request.IsHttps, IsEssential = true, Path = "/", MaxAge = TimeSpan.FromDays(365)
    });
    return id;
}

app.MapGet("/api/conversations", (HttpContext ctx, ChatHistory history, Func<DateTime> now) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { conversations = history.List(ClientId(ctx)), now = ChatHistory.Stamp(now()) });
});
app.MapGet("/api/conversations/{id}", (string id, HttpContext ctx, ChatService chat) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    return chat.OpenConversation(id, ClientId(ctx)) is { } c ? Results.Ok(c) : Results.NotFound(new { error = "Không tìm thấy cuộc trò chuyện này." });
});
app.MapDelete("/api/conversations/{id}", (string id, HttpContext ctx, ChatService chat) =>
    chat.DeleteConversations(id, ClientId(ctx)) > 0 ? Results.NoContent() : Results.NotFound(new { error = "Không tìm thấy cuộc trò chuyện này." }));
app.MapDelete("/api/conversations", (HttpContext ctx, ChatService chat) =>
{
    chat.DeleteConversations(null, ClientId(ctx));
    return Results.NoContent();
});

app.MapPost("/api/chat", async (ChatRequest req, HttpContext ctx, ChatService chat, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await chat.HandleAsync(req.Message, req.SessionToken, ct, ClientId(ctx)));
    }
    catch (ChatInputException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).RequireRateLimiting("chat");

// Xuất lịch trình, câu trả lời hoặc cả cuộc trò chuyện ra PDF, Word, văn bản. Nội dung do trình duyệt gửi lên, máy chủ không lưu lại.
using var luotXuat = new SemaphoreSlim(2);   // dựng tối đa hai file một lúc: máy chủ miễn phí chỉ có 512 MB bộ nhớ
app.MapPost("/api/xuat", async (XuatRequest req, HttpContext ctx, ITravelRepository repo, Func<DateTime> now, IWebHostEnvironment env, CancellationToken ct) =>
{
    await luotXuat.WaitAsync(ct);
    try
    {
        var ban = XuatNoiDung.Tao(req, repo.GetSnapshot(), now());
        var logo = Path.Combine(env.WebRootPath, "icon-192.png");
        var dang = req.Dang ?? "";
        var (file, kieu) = XuatNoiDung.Xuat(ban, dang, File.Exists(logo) ? File.ReadAllBytes(logo) : null);
        ctx.Response.Headers.CacheControl = "no-store";
        return Results.File(file, kieu, XuatNoiDung.TenFile(ban, dang));
    }
    catch (ChatInputException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    finally { luotXuat.Release(); }
}).RequireRateLimiting("xuat").WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(XuatNoiDung.SoByteToiDa));

// Chỉ mục quán ăn dựng mất vài giây trên máy chủ miễn phí: làm sẵn sau khi web đã mở
app.Lifetime.ApplicationStarted.Register(() => Task.Run(async () =>
{
    await Task.Delay(2000);
    try { TimQuan.LamNong(app.Services.GetRequiredService<ITravelRepository>().GetSnapshot()); } catch (Exception ex) { app.Logger.LogWarning(ex, "Chưa dựng được chỉ mục quán ăn"); }
}));
if (GoiChiaSe.Bat) app.Lifetime.ApplicationStarted.Register(() => GoiChiaSe.DaChay(app.Urls.First()));
await app.RunAsync();
return 0;


/// <summary>Phiên bản mã. In ra khi khởi động để biết đang chạy đúng bản mới nhất.</summary>
static class AppInfo
{
    public const string Version = "v2.8.0 (2027-01-02): tìm quán ăn quanh khu vực, nút Google Maps, số khẩn cấp, bệnh viện, đại sứ quán, công an; 235 điểm đến, 1.500 địa điểm, 959 món ăn, 19.537 quán ăn, cà phê trong nước, đủ 34 tỉnh thành mới và 63 tỉnh thành cũ, 44 quốc gia và vùng lãnh thổ; prompt v4, hiểu vùng miền, nơi lân cận, câu hỏi nối tiếp";
}
