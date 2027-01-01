using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DuLichChatbot;

public record LlmMessage(string Role, string Content);

public record LlmResult(string Text, int? TotalTokens, int PromptTokens = 0, int CompletionTokens = 0, bool Truncated = false);

public interface ILlmClient
{
    Task<LlmResult> CompleteAsync(IReadOnlyList<LlmMessage> messages, CancellationToken ct);
}

/// <summary>Lỗi khi gọi LLM. Thông điệp chỉ dùng để ghi log, không hiển thị cho khách.</summary>
public sealed class LlmException : Exception
{
    public int? StatusCode { get; }

    public LlmException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, inner) => StatusCode = statusCode;
}

/// <summary>
/// Client cho mọi API theo chuẩn OpenAI "chat/completions" (OpenAI và các nhà cung cấp tương thích).
/// Có timeout từng lần gọi, tự thử lại tối đa 3 lần khi gặp 429/5xx/lỗi mạng/timeout (theo Retry-After nếu máy chủ yêu cầu chờ ngắn),
/// sau đó chuyển sang các mô hình dự phòng trong LLM_FALLBACK_MODELS nếu có.
/// </summary>
public sealed class OpenAiCompatibleClient : ILlmClient
{
    private const int MaxAttempts = 3;
    private static readonly Regex RetryIn = new(@"retry in (\d+(?:\.\d+)?)s", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly HttpClient _http;
    private readonly AppSettings _settings;
    private readonly ILogger<OpenAiCompatibleClient> _log;

    public OpenAiCompatibleClient(HttpClient http, AppSettings settings, ILogger<OpenAiCompatibleClient> log)
    {
        _http = http;
        _settings = settings;
        _log = log;
    }

    public async Task<LlmResult> CompleteAsync(IReadOnlyList<LlmMessage> messages, CancellationToken ct)
    {
        var models = _settings.FallbackModels.Where(m => m != _settings.Model).Prepend(_settings.Model).ToList();
        for (var i = 0; ; i++)
        {
            try { return await CompleteWithAsync(models[i], messages, i + 1 < models.Count, ct); }
            catch (LlmException ex) when (i + 1 < models.Count && ex.StatusCode is 404 or 429 or >= 500)
            {
                _log.LogWarning("Mô hình {Model} không dùng được (HTTP {Status}), chuyển sang {Next}", models[i], ex.StatusCode, models[i + 1]);
            }
        }
    }

    private async Task<LlmResult> CompleteWithAsync(string model, IReadOnlyList<LlmMessage> messages, bool hasFallback, CancellationToken ct)
    {
        var body = BuildBody(model, messages);
        var url = _settings.BaseUrl.TrimEnd('/') + "/chat/completions";

        for (var attempt = 1; ; attempt++)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSeconds));

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);

                using var response = await _http.SendAsync(request, cts.Token);
                var text = await response.Content.ReadAsStringAsync(cts.Token);

                if (response.IsSuccessStatusCode) return Parse(text);

                var status = (int)response.StatusCode;
                _log.LogWarning("LLM trả về HTTP {Status} (lần {Attempt}/{Max}): {Body}",
                    status, attempt, MaxAttempts, Truncate(text, 300));

                // Gemini ghi thời gian chờ trong thân phản hồi ("Please retry in 27.02s"), không phải lúc nào cũng có header Retry-After
                var wait = response.Headers.RetryAfter?.Delta;
                if (wait is null && status == 429 && RetryIn.Match(text) is { Success: true } m)
                    wait = TimeSpan.FromSeconds(Math.Ceiling(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)));
                // Hết hạn mức ngày thì chờ không giúp được; hết hạn mức phút (gói miễn phí 15 lần/phút) thì chờ tối đa 35 giây, trừ khi có mô hình dự phòng
                var outOfQuota = status == 429 && (text.Contains("PerDay", StringComparison.OrdinalIgnoreCase) || text.Contains("per day", StringComparison.OrdinalIgnoreCase)
                                                   || wait > TimeSpan.FromSeconds(hasFallback ? 5 : 35));
                if (IsRetryable(status) && !outOfQuota && attempt < MaxAttempts)
                {
                    if (wait > TimeSpan.Zero) await Task.Delay(wait.Value, ct); else await BackoffAsync(attempt, ct);
                    continue;
                }
                throw new LlmException($"LLM trả về HTTP {status}", status);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // Hết thời gian chờ của lần gọi này (không phải do khách hủy)
                _log.LogWarning("LLM quá thời gian {Seconds}s (lần {Attempt}/{Max})",
                    _settings.TimeoutSeconds, attempt, MaxAttempts);
                if (attempt >= MaxAttempts) throw new LlmException("LLM quá thời gian chờ", 504);
                await BackoffAsync(attempt, ct);
            }
            catch (HttpRequestException ex)
            {
                _log.LogWarning(ex, "Lỗi mạng khi gọi LLM (lần {Attempt}/{Max})", attempt, MaxAttempts);
                if (attempt >= MaxAttempts) throw new LlmException("Không kết nối được tới LLM", null, ex);
                await BackoffAsync(attempt, ct);
            }
        }
    }

    private string BuildBody(string model, IReadOnlyList<LlmMessage> messages)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = model,
            ["messages"] = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray(),
            [_settings.MaxTokensParam] = _settings.MaxTokens,
        };
        // Một số mô hình mới không cho đổi temperature: đặt LLM_SEND_TEMPERATURE=false trong .env
        if (_settings.SendTemperature) payload["temperature"] = _settings.Temperature;
        // Giảm mức "suy nghĩ" của mô hình có bước suy luận để trả lời nhanh hơn (chỉ gửi khi có cấu hình)
        if (_settings.ReasoningEffort is not null) payload["reasoning_effort"] = _settings.ReasoningEffort;
        return JsonSerializer.Serialize(payload);
    }

    private static LlmResult Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var choice = root.GetProperty("choices")[0];
            var content = choice.GetProperty("message").GetProperty("content").GetString();
            var truncated = choice.TryGetProperty("finish_reason", out var reason) && reason.ValueKind == JsonValueKind.String && reason.GetString() == "length";
            if (string.IsNullOrWhiteSpace(content)) throw new LlmException("LLM trả về nội dung rỗng");

            int? tokens = null;
            int prompt = 0, completion = 0;
            if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
            {
                if (usage.TryGetProperty("total_tokens", out var total) && total.ValueKind == JsonValueKind.Number)
                    tokens = total.GetInt32();
                if (usage.TryGetProperty("prompt_tokens", out var pt) && pt.ValueKind == JsonValueKind.Number)
                    prompt = pt.GetInt32();
                if (usage.TryGetProperty("completion_tokens", out var ctk) && ctk.ValueKind == JsonValueKind.Number)
                    completion = ctk.GetInt32();
                // Một số nhà cung cấp tính token "suy nghĩ" vào total nhưng không vào completion: phần chênh lệch tính như đầu ra
                if (tokens is int t && t > prompt + completion) completion = t - prompt;
            }
            return new LlmResult(content.Trim(), tokens, prompt, completion, truncated);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException
                                       or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new LlmException("Phản hồi của LLM không đúng định dạng", null, ex);
        }
    }

    private static bool IsRetryable(int status) => status == 429 || status >= 500;

    private static Task BackoffAsync(int attempt, CancellationToken ct) =>
        Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), ct);

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}
