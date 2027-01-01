using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

namespace DuLichChatbot;

/// <summary>
/// Chạy như một trang web công khai (Render hoặc nơi khác đặt biến PORT). Mọi người dùng chung một API key,
/// nên giới hạn số câu hỏi: mỗi địa chỉ IP theo phút và theo ngày, và cả trang theo ngày.
/// Chạy trên máy cá nhân (không có PORT) thì giữ như cũ: chỉ nghe localhost, 20 câu mỗi phút.
/// </summary>
public static class WebCongKhai
{
    public static readonly int? Cong = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var p) && p is > 0 and < 65536 ? p : null;
    public static bool Bat => Cong is not null;

    private static int So(string ten, int macDinh) => int.TryParse(Environment.GetEnvironmentVariable(ten), out var v) && v > 0 ? v : macDinh;

    /// <summary>
    /// Địa chỉ người dùng. Máy chủ web nằm sau proxy nên RemoteIpAddress là của proxy. Render đi qua Cloudflare, và Cloudflare
    /// luôn ghi đè CF-Connecting-IP nên không giả được. X-Forwarded-For (giả được) chỉ dùng khi thiếu header đó,
    /// để không gộp mọi người thành một; giới hạn cả trang theo ngày vẫn bảo vệ hạn mức.
    /// </summary>
    public static string DiaChi(HttpContext ctx) =>
        Bat && new[] { "CF-Connecting-IP", "X-Forwarded-For" }.Select(h => ctx.Request.Headers[h].ToString().Split(',')[0].Trim())
            .FirstOrDefault(x => x.Length is > 0 and < 64) is { } ip ? ip
        : ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions Cua(int soLan, TimeSpan trong) => new() { PermitLimit = soLan, Window = trong, QueueLimit = 0 };

    public static void GioiHan(Microsoft.AspNetCore.RateLimiting.RateLimiterOptions o)
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        o.AddPolicy("xuat", ctx => RateLimitPartition.GetFixedWindowLimiter(DiaChi(ctx), _ => Cua(20, TimeSpan.FromMinutes(1))));
        if (!Bat)
        {
            o.AddPolicy("chat", ctx => RateLimitPartition.GetFixedWindowLimiter(DiaChi(ctx), _ => Cua(20, TimeSpan.FromMinutes(1))));
            return;
        }

        var moiPhut = So("WEB_LIMIT_PER_MINUTE", 8);
        var moiNgay = So("WEB_LIMIT_PER_DAY", 60);
        var tong = So("WEB_LIMIT_TOTAL_PER_DAY", 400);
        static bool LaChat(HttpContext c) => HttpMethods.IsPost(c.Request.Method) && c.Request.Path.StartsWithSegments("/api/chat");
        // Theo phút xét trước: câu bị chặn vì gửi dồn không trừ vào lượt của cả trang
        o.GlobalLimiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<HttpContext, string>(c => LaChat(c) ? RateLimitPartition.GetFixedWindowLimiter("phut " + DiaChi(c), _ => Cua(moiPhut, TimeSpan.FromMinutes(1))) : RateLimitPartition.GetNoLimiter("")),
            PartitionedRateLimiter.Create<HttpContext, string>(c => LaChat(c) ? RateLimitPartition.GetFixedWindowLimiter("ngay " + DiaChi(c), _ => Cua(moiNgay, TimeSpan.FromDays(1))) : RateLimitPartition.GetNoLimiter("")),
            PartitionedRateLimiter.Create<HttpContext, string>(c => LaChat(c) ? RateLimitPartition.GetFixedWindowLimiter("tong", _ => Cua(tong, TimeSpan.FromDays(1))) : RateLimitPartition.GetNoLimiter("")));
        o.AddPolicy("chat", _ => RateLimitPartition.GetNoLimiter(""));
        o.OnRejected = async (c, ct) =>
        {
            var lau = c.Lease.TryGetMetadata(MetadataName.RetryAfter, out var cho) && cho > TimeSpan.FromMinutes(2);
            await c.HttpContext.Response.WriteAsJsonAsync(new
            {
                error = lau ? "Chatbot đã hết lượt hỏi miễn phí của hôm nay. Mời bạn quay lại vào ngày mai."
                            : "Bạn gửi quá nhanh. Chờ khoảng một phút rồi gửi lại."
            }, ct);
        };
    }

    /// <summary>HTTPS do proxy lo, máy chủ chỉ thấy HTTP: đọc X-Forwarded-Proto để cookie được đánh dấu Secure.</summary>
    public static void DungProxy(WebApplication app)
    {
        if (!Bat) return;
        var o = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto };
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
        app.UseForwardedHeaders(o);
    }
}
