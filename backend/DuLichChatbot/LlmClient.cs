using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DuLichChatbot;

public record LlmMessage(string Role, string Content);

public record LlmResult(string Text, int? TotalTokens, int PromptTokens = 0, int CompletionTokens = 0);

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
/// Có timeout từng lần gọi, tự thử lại tối đa 3 lần khi gặp 429/5xx/lỗi mạng/timeout.
/// </summary>
public sealed class OpenAiCompatibleClient : ILlmClient
{
    private const int MaxAttempts = 3;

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
        var body = BuildBody(messages);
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

                if (IsRetryable(status) && attempt < MaxAttempts)
                {
                    await BackoffAsync(attempt, ct);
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

    private string BuildBody(IReadOnlyList<LlmMessage> messages)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = _settings.Model,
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
            var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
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
            return new LlmResult(content.Trim(), tokens, prompt, completion);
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
