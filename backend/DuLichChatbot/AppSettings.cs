using System.Globalization;

namespace DuLichChatbot;

/// <summary>Toàn bộ cấu hình đọc từ biến môi trường (.env). API key chỉ tồn tại ở backend.</summary>
public sealed record AppSettings(
    string ApiKey,
    string BaseUrl,
    string Model,
    double Temperature,
    int MaxTokens,
    int TimeoutSeconds,
    string MaxTokensParam,
    bool SendTemperature,
    string? ReasoningEffort,
    string DbPath,
    string PromptPath,
    int MaxMessageLength,
    int MaxHistoryMessages,
    DateTime? NowOverride,
    bool DemoAllowUnverified,
    decimal PriceInputPer1M,
    decimal PriceOutputPer1M,
    decimal? UsdToVnd,
    string? AdminToken = null,   // mã quản trị cho /api/usage; để trống thì tắt endpoint
    string HistoryDbPath = "")   // file lịch sử trò chuyện
{
    /// <summary>Mô hình dự phòng (LLM_FALLBACK_MODELS, cách nhau dấu phẩy): dùng khi mô hình chính hết hạn mức (429), quá tải (5xx) hoặc không tồn tại (404).</summary>
    public IReadOnlyList<string> FallbackModels { get; init; } = [];

    public static AppSettings Load(string contentRoot)
    {
        var apiKey = Env("LLM_API_KEY", "");
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(
                "Thiếu LLM_API_KEY. Hãy sao chép .env.example thành .env rồi điền API key (không commit file .env).");

        var dbPath = Path.GetFullPath(Env("DB_PATH", "../../02_Data_DuLich/du_lich.db"), contentRoot);
        var defaultPrompt = Path.Combine(AppContext.BaseDirectory, "prompts", "system_prompt_v4.md");
        var promptPath = Path.GetFullPath(Env("PROMPT_PATH", defaultPrompt), contentRoot);

        DateTime? nowOverride = null;
        var rawNow = Env("NOW_OVERRIDE", Env("CAFE_NOW_OVERRIDE", ""));
        if (rawNow.Length > 0)
        {
            if (!DateTime.TryParse(rawNow, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                throw new InvalidOperationException("NOW_OVERRIDE sai định dạng, ví dụ: 2026-12-20T15:00:00");
            nowOverride = parsed;
        }

        return new AppSettings(
            ApiKey: apiKey.Trim(),
            BaseUrl: Env("LLM_BASE_URL", "https://api.openai.com/v1"),
            Model: Env("LLM_MODEL", "gpt-4o-mini"),
            Temperature: double.Parse(Env("LLM_TEMPERATURE", "0.3"), CultureInfo.InvariantCulture),
            MaxTokens: int.Parse(Env("LLM_MAX_TOKENS", "2000"), CultureInfo.InvariantCulture),
            TimeoutSeconds: int.Parse(Env("LLM_TIMEOUT_SECONDS", "30"), CultureInfo.InvariantCulture),
            MaxTokensParam: Env("LLM_MAX_TOKENS_PARAM", "max_tokens"),
            SendTemperature: !string.Equals(Env("LLM_SEND_TEMPERATURE", "true"), "false", StringComparison.OrdinalIgnoreCase),
            ReasoningEffort: Env("LLM_REASONING_EFFORT", "") is { Length: > 0 } effort ? effort : null,
            DbPath: dbPath,
            PromptPath: promptPath,
            MaxMessageLength: int.Parse(Env("MAX_MESSAGE_LENGTH", "500"), CultureInfo.InvariantCulture),
            MaxHistoryMessages: int.Parse(Env("MAX_HISTORY_MESSAGES", "10"), CultureInfo.InvariantCulture),
            NowOverride: nowOverride,
            DemoAllowUnverified: string.Equals(Env("DEMO_ALLOW_UNVERIFIED", "false"), "true", StringComparison.OrdinalIgnoreCase),
            PriceInputPer1M: decimal.Parse(Env("LLM_PRICE_INPUT_PER_1M_USD", "0"), CultureInfo.InvariantCulture),
            PriceOutputPer1M: decimal.Parse(Env("LLM_PRICE_OUTPUT_PER_1M_USD", "0"), CultureInfo.InvariantCulture),
            UsdToVnd: Env("USD_TO_VND", "") is { Length: > 0 } rate ? decimal.Parse(rate, CultureInfo.InvariantCulture) : null,
            AdminToken: Env("ADMIN_TOKEN", "") is { Length: >= 16 } admin ? admin : null,
            HistoryDbPath: Path.GetFullPath(Env("HISTORY_DB_PATH", "data/lich_su.db"), contentRoot))
        {
            FallbackModels = Env("LLM_FALLBACK_MODELS", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        };
    }

    private static string Env(string key, string fallback)
    {
        var v = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();
    }
}
