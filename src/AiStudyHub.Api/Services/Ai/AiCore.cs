using System.Text;
using System.Text.Json;

namespace AiStudyHub.Api.Services.Ai;

public class AiOptions
{
    /// <summary>Gemini | OpenAI | Local</summary>
    public string Provider { get; set; } = "Gemini";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-2.5-flash";
    public string BaseUrl { get; set; } = string.Empty;
    public int MaxOutputTokens { get; set; } = 1024;
    public int MaxInputChars { get; set; } = 2000;
    public int MaxContextChars { get; set; } = 6000;
    public int HistoryTurns { get; set; } = 8;
    public int DailyTokenLimitPerUser { get; set; } = 60000;
    public int TimeoutSeconds { get; set; } = 40;
}

public enum AiTask { Chat, Explain, Summarize, Quiz }

public record AiMessage(string Role, string Content); // Role: "user" | "assistant"

public class AiRequest
{
    public AiTask Task { get; set; }
    public string SystemPrompt { get; set; } = string.Empty;
    public List<AiMessage> History { get; set; } = new();
    public string UserPrompt { get; set; } = string.Empty;
    /// <summary>Câu hỏi gốc của người dùng (không kèm khung prompt) - dùng cho provider offline.</summary>
    public string RawQuestion { get; set; } = string.Empty;
    public string? LessonTitle { get; set; }
    public string? LessonContent { get; set; }
    public int QuizCount { get; set; } = 5;
    public bool JsonMode { get; set; }
    public int MaxOutputTokens { get; set; } = 1024;
}

public record AiCompletion(string Text, int PromptTokens, int CompletionTokens);

public class AiProviderException : Exception
{
    public int StatusCode { get; }
    public AiProviderException(string message, int statusCode = 502) : base(message) => StatusCode = statusCode;
}

public interface IAiProvider
{
    string Name { get; }
    string Model { get; }
    bool IsExternal { get; }
    Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct);
}

internal static class ProviderHttp
{
    /// <summary>Đọc response; ném AiProviderException với thông báo gọn (không lộ API key).</summary>
    public static async Task<JsonDocument> ReadAsync(HttpResponseMessage resp, string provider, CancellationToken ct)
    {
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            var detail = TryExtractError(raw);
            var code = (int)resp.StatusCode;
            var msg = code switch
            {
                400 => $"{provider} từ chối yêu cầu: {detail}",
                401 or 403 => $"API key của {provider} không hợp lệ hoặc không có quyền ({detail}).",
                429 => $"{provider} đang giới hạn tốc độ/quota. Hãy thử lại sau ít phút.",
                _ => $"{provider} lỗi {code}: {detail}"
            };
            throw new AiProviderException(msg, code == 429 ? 429 : 502);
        }
        try { return JsonDocument.Parse(raw); }
        catch (JsonException) { throw new AiProviderException($"{provider} trả về dữ liệu không hợp lệ."); }
    }

    private static string TryExtractError(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e))
            {
                if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("message", out var m)) return Trunc(m.GetString());
                if (e.ValueKind == JsonValueKind.String) return Trunc(e.GetString());
            }
        }
        catch (JsonException) { }
        return Trunc(raw);
    }

    private static string Trunc(string? s) => string.IsNullOrEmpty(s) ? "không rõ" : (s.Length > 200 ? s[..200] + "…" : s);

    public static int EstimateTokens(string text) => Math.Max(1, text.Length / 4);
}

// -----------------------------------------------------------------------------
// Google Gemini (generateContent REST API)
// -----------------------------------------------------------------------------
public class GeminiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly AiOptions _o;

    public GeminiProvider(HttpClient http, Microsoft.Extensions.Options.IOptions<AiOptions> o)
    {
        _http = http;
        _o = o.Value;
    }

    public string Name => "Gemini";
    public string Model => string.IsNullOrWhiteSpace(_o.Model) ? "gemini-2.5-flash" : _o.Model;
    public bool IsExternal => true;

    public async Task<AiCompletion> CompleteAsync(AiRequest r, CancellationToken ct)
    {
        var contents = new List<object>();
        foreach (var m in r.History)
            contents.Add(new { role = m.Role == "assistant" ? "model" : "user", parts = new[] { new { text = m.Content } } });
        contents.Add(new { role = "user", parts = new[] { new { text = r.UserPrompt } } });

        var gen = new Dictionary<string, object>
        {
            ["maxOutputTokens"] = r.MaxOutputTokens,
            ["temperature"] = r.JsonMode ? 0.4 : 0.6
        };
        if (r.JsonMode) gen["responseMimeType"] = "application/json";
        // Dòng 2.5-flash: tắt "thinking" để token không bị tiêu hết trước khi sinh câu trả lời.
        if (Model.Contains("2.5-flash", StringComparison.OrdinalIgnoreCase))
            gen["thinkingConfig"] = new { thinkingBudget = 0 };

        var body = new Dictionary<string, object>
        {
            ["systemInstruction"] = new { parts = new[] { new { text = r.SystemPrompt } } },
            ["contents"] = contents,
            ["generationConfig"] = gen
        };

        var baseUrl = string.IsNullOrWhiteSpace(_o.BaseUrl) ? "https://generativelanguage.googleapis.com/v1beta" : _o.BaseUrl.TrimEnd('/');
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/models/{Uri.EscapeDataString(Model)}:generateContent")
        {
            Content = System.Net.Http.Json.JsonContent.Create(body)
        };
        req.Headers.Add("x-goog-api-key", _o.ApiKey); // header, không đưa key lên URL/log

        using var resp = await _http.SendAsync(req, ct);
        using var doc = await ProviderHttp.ReadAsync(resp, Name, ct);
        var root = doc.RootElement;

        var sb = new StringBuilder();
        string? finish = null;
        if (root.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
        {
            var c0 = cands[0];
            if (c0.TryGetProperty("finishReason", out var fr)) finish = fr.GetString();
            if (c0.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts))
                foreach (var p in parts.EnumerateArray())
                    if (p.TryGetProperty("text", out var t)) sb.Append(t.GetString());
        }
        if (sb.Length == 0)
            throw new AiProviderException(finish == "SAFETY"
                ? "Gemini từ chối trả lời vì lý do an toàn nội dung."
                : "Gemini không trả về nội dung.");

        int pt = 0, ct2 = 0;
        if (root.TryGetProperty("usageMetadata", out var u))
        {
            if (u.TryGetProperty("promptTokenCount", out var a)) pt = a.GetInt32();
            if (u.TryGetProperty("candidatesTokenCount", out var b)) ct2 = b.GetInt32();
        }
        return new AiCompletion(sb.ToString(), pt, ct2);
    }
}

// -----------------------------------------------------------------------------
// OpenAI (và API tương thích OpenAI: Groq, OpenRouter, ... qua Ai:BaseUrl)
// -----------------------------------------------------------------------------
public class OpenAiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly AiOptions _o;

    public OpenAiProvider(HttpClient http, Microsoft.Extensions.Options.IOptions<AiOptions> o)
    {
        _http = http;
        _o = o.Value;
    }

    public string Name => "OpenAI";
    public string Model => string.IsNullOrWhiteSpace(_o.Model) || _o.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase)
        ? "gpt-4o-mini" : _o.Model;
    public bool IsExternal => true;

    public async Task<AiCompletion> CompleteAsync(AiRequest r, CancellationToken ct)
    {
        var messages = new List<object> { new { role = "system", content = r.SystemPrompt } };
        foreach (var m in r.History) messages.Add(new { role = m.Role, content = m.Content });
        messages.Add(new { role = "user", content = r.UserPrompt });

        var body = new Dictionary<string, object>
        {
            ["model"] = Model,
            ["messages"] = messages,
            ["max_completion_tokens"] = r.MaxOutputTokens,
            ["temperature"] = r.JsonMode ? 0.4 : 0.6
        };
        if (r.JsonMode) body["response_format"] = new { type = "json_object" };

        var baseUrl = string.IsNullOrWhiteSpace(_o.BaseUrl) ? "https://api.openai.com/v1" : _o.BaseUrl.TrimEnd('/');
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
        {
            Content = System.Net.Http.Json.JsonContent.Create(body)
        };
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _o.ApiKey);

        using var resp = await _http.SendAsync(req, ct);
        using var doc = await ProviderHttp.ReadAsync(resp, Name, ct);
        var root = doc.RootElement;

        string? text = null;
        if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0
            && choices[0].TryGetProperty("message", out var msg) && msg.TryGetProperty("content", out var c))
            text = c.GetString();
        if (string.IsNullOrWhiteSpace(text)) throw new AiProviderException("OpenAI không trả về nội dung.");

        int pt = 0, ct2 = 0;
        if (root.TryGetProperty("usage", out var u))
        {
            if (u.TryGetProperty("prompt_tokens", out var a)) pt = a.GetInt32();
            if (u.TryGetProperty("completion_tokens", out var b)) ct2 = b.GetInt32();
        }
        return new AiCompletion(text!, pt, ct2);
    }
}
