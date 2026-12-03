using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AlShifaFaqBot.Cli.Configuration;
using AlShifaFaqBot.Cli.Models;

namespace AlShifaFaqBot.Cli.Services;

public interface ILlmClient
{
    Task<LlmCompletionResult> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken);
}

public sealed class LlmProviderException : Exception
{
    public HttpStatusCode? StatusCode { get; }

    public LlmProviderException(string message, HttpStatusCode? statusCode = null, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
    }

    public LlmProviderException() : base()
    {
    }

    public LlmProviderException(string? message) : base(message)
    {
    }

    public LlmProviderException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}

public sealed class HttpLlmClient : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly BotConfig _config;
    private const int MaxAttempts = 3;

    public HttpLlmClient(HttpClient httpClient, BotConfig config)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public async Task<LlmCompletionResult> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_config.Provider is LlmProvider.Groq or LlmProvider.Gemini &&
            string.IsNullOrWhiteSpace(_config.ApiKey))
        {
            var keyName = _config.Provider == LlmProvider.Groq ? "GROQ_API_KEY" : "GEMINI_API_KEY";
            throw new LlmProviderException(
                $"مفتاح الربط {keyName} غير مضبوط. أضفه في ملف .env أو متغيرات البيئة.");
        }

        var stopwatch = Stopwatch.StartNew();

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            using var httpRequest = BuildHttpRequest(request);
            HttpResponseMessage response;

            try
            {
                response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt == MaxAttempts)
                    throw new LlmProviderException("انتهت مهلة الاتصال بمزود الذكاء الاصطناعي.", null, ex);

                await Task.Delay(TimeSpan.FromMilliseconds(attempt * 600), cancellationToken);
                continue;
            }
            catch (HttpRequestException ex)
            {
                if (attempt == MaxAttempts)
                    throw new LlmProviderException($"تعذر الاتصال بمزود {_config.Provider}: {ex.Message}", null, ex);

                await Task.Delay(TimeSpan.FromMilliseconds(attempt * 600), cancellationToken);
                continue;
            }

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    stopwatch.Stop();
                    return ParseResponse(_config.Provider, request.Model, responseBody, stopwatch.ElapsedMilliseconds);
                }

                var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                                  (int)response.StatusCode >= 500;

                if (!isTransient || attempt == MaxAttempts)
                {
                    var safeDetails = TruncateError(responseBody);
                    throw new LlmProviderException(
                        $"فشل الطلب لمزود {_config.Provider} (HTTP {(int)response.StatusCode}): {safeDetails}",
                        response.StatusCode);
                }

                var retryDelay = GetRetryDelay(response, attempt);
                await Task.Delay(retryDelay, cancellationToken);
                continue;
            }
        }

        throw new LlmProviderException($"فشل الطلب لمزود {_config.Provider} بعد عدة محاولات.");
    }

    private HttpRequestMessage BuildHttpRequest(LlmCompletionRequest request)
    {
        return _config.Provider switch
        {
            LlmProvider.Groq => BuildGroqRequest(request),
            LlmProvider.Gemini => BuildGeminiRequest(request),
            LlmProvider.Ollama => BuildOllamaRequest(request),
            _ => throw new ArgumentOutOfRangeException(nameof(_config.Provider))
        };
    }

    private HttpRequestMessage BuildGroqRequest(LlmCompletionRequest request)
    {
        var url = $"{_config.BaseUrl}/chat/completions";
        var payload = new JsonObject
        {
            ["model"] = request.Model,
            ["temperature"] = request.Temperature,
            ["response_format"] = new JsonObject { ["type"] = "json_object" },
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "system", ["content"] = request.SystemPrompt },
                new JsonObject { ["role"] = "user", ["content"] = request.UserPrompt }
            }
        };

        var msg = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json")
        };
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        return msg;
    }

    private HttpRequestMessage BuildGeminiRequest(LlmCompletionRequest request)
    {
        var url = $"{_config.BaseUrl}/models/{Uri.EscapeDataString(request.Model)}:generateContent";
        var payload = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray
                {
                    new JsonObject { ["text"] = request.SystemPrompt }
                }
            },
            ["contents"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray
                    {
                        new JsonObject { ["text"] = request.UserPrompt }
                    }
                }
            },
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = request.Temperature,
                ["responseMimeType"] = "application/json"
            }
        };

        var msg = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json")
        };
        msg.Headers.Add("x-goog-api-key", _config.ApiKey);
        return msg;
    }

    private HttpRequestMessage BuildOllamaRequest(LlmCompletionRequest request)
    {
        var url = $"{_config.BaseUrl}/api/chat";
        var payload = new JsonObject
        {
            ["model"] = request.Model,
            ["stream"] = false,
            ["format"] = "json",
            ["options"] = new JsonObject
            {
                ["temperature"] = request.Temperature
            },
            ["messages"] = new JsonArray
            {
                new JsonObject { ["role"] = "system", ["content"] = request.SystemPrompt },
                new JsonObject { ["role"] = "user", ["content"] = request.UserPrompt }
            }
        };

        return new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json")
        };
    }

    internal static LlmCompletionResult ParseResponse(
        LlmProvider provider,
        string modelUsed,
        string responseBody,
        long latencyMs)
    {
        using var doc = JsonDocument.Parse(responseBody);
        var root = doc.RootElement;

        return provider switch
        {
            LlmProvider.Groq => ParseOpenAiCompatible(provider, modelUsed, root, latencyMs),
            LlmProvider.Gemini => ParseGemini(modelUsed, root, latencyMs),
            LlmProvider.Ollama => ParseOllama(modelUsed, root, latencyMs),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };
    }

    private static LlmCompletionResult ParseOpenAiCompatible(
        LlmProvider provider,
        string modelUsed,
        JsonElement root,
        long latencyMs)
    {
        var content = root.GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        var usage = TokenUsage.Zero;
        if (root.TryGetProperty("usage", out var usageElem))
        {
            var input = TryGetInt(usageElem, "prompt_tokens");
            var output = TryGetInt(usageElem, "completion_tokens");
            var total = TryGetInt(usageElem, "total_tokens");
            usage = new TokenUsage(input, output, total > 0 ? total : input + output);
        }

        return new LlmCompletionResult(content, usage, modelUsed, provider, latencyMs);
    }

    private static LlmCompletionResult ParseGemini(string modelUsed, JsonElement root, long latencyMs)
    {
        var candidates = root.GetProperty("candidates");
        var parts = candidates[0].GetProperty("content").GetProperty("parts");
        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var textElem))
                sb.Append(textElem.GetString());
        }

        var usage = TokenUsage.Zero;
        if (root.TryGetProperty("usageMetadata", out var meta))
        {
            var input = TryGetInt(meta, "promptTokenCount");
            var output = TryGetInt(meta, "candidatesTokenCount");
            var total = TryGetInt(meta, "totalTokenCount");
            usage = new TokenUsage(input, output, total > 0 ? total : input + output);
        }

        return new LlmCompletionResult(sb.ToString(), usage, modelUsed, LlmProvider.Gemini, latencyMs);
    }

    private static LlmCompletionResult ParseOllama(string modelUsed, JsonElement root, long latencyMs)
    {
        var content = root.GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
        var input = TryGetInt(root, "prompt_eval_count");
        var output = TryGetInt(root, "eval_count");
        var usage = new TokenUsage(input, output, input + output);

        return new LlmCompletionResult(content, usage, modelUsed, LlmProvider.Ollama, latencyMs);
    }

    private static int TryGetInt(JsonElement elem, string propertyName)
    {
        return elem.TryGetProperty(propertyName, out var prop) && prop.TryGetInt32(out var val)
            ? val
            : 0;
    }

    private static TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta && delta > TimeSpan.Zero)
        {
            var capped = delta > TimeSpan.FromSeconds(15) ? TimeSpan.FromSeconds(15) : delta;
            return capped;
        }

        return TimeSpan.FromMilliseconds(attempt * 600);
    }

    private static string TruncateError(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return "استجابة فارغة من الخادم";

        var clean = body.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return clean.Length <= 220 ? clean : clean[..220] + "...";
    }
}
