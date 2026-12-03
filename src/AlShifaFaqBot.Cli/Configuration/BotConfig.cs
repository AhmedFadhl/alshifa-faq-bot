using AlShifaFaqBot.Cli.Models;

namespace AlShifaFaqBot.Cli.Configuration;

public sealed record BotConfig(
    LlmProvider Provider,
    string Model,
    string BaseUrl,
    string ApiKey,
    double Temperature,
    int TimeoutSeconds,
    string FaqPath);

public static class BotConfigLoader
{
    public static BotConfig Load(
        string[] args,
        string? workingDirectory = null,
        IReadOnlyDictionary<string, string?>? environmentOverrides = null)
    {
        var cwd = workingDirectory ?? Directory.GetCurrentDirectory();
        var dotenv = LoadDotEnv(cwd);

        string GetSetting(string key, string fallback = "")
        {
            if (environmentOverrides is not null &&
                environmentOverrides.TryGetValue(key, out var overrideVal) &&
                !string.IsNullOrWhiteSpace(overrideVal))
            {
                return overrideVal.Trim();
            }

            var envVal = Environment.GetEnvironmentVariable(key);
            if (!string.IsNullOrWhiteSpace(envVal))
                return envVal.Trim();

            if (dotenv.TryGetValue(key, out var dotVal) && !string.IsNullOrWhiteSpace(dotVal))
                return dotVal.Trim();

            return fallback;
        }

        var providerRaw = GetArgValue(args, "--provider") ?? GetSetting("LLM_PROVIDER", "groq");
        var provider = ParseProvider(providerRaw);

        var (defaultModel, defaultBaseUrl, keyEnvName) = provider switch
        {
            LlmProvider.Groq => (
                GetSetting("GROQ_MODEL", "openai/gpt-oss-20b"),
                GetSetting("GROQ_BASE_URL", "https://api.groq.com/openai/v1"),
                "GROQ_API_KEY"),
            LlmProvider.Gemini => (
                GetSetting("GEMINI_MODEL", "gemini-3.5-flash-lite"),
                GetSetting("GEMINI_BASE_URL", "https://generativelanguage.googleapis.com/v1beta"),
                "GEMINI_API_KEY"),
            LlmProvider.Ollama => (
                GetSetting("OLLAMA_MODEL", "qwen2.5:7b"),
                GetSetting("OLLAMA_BASE_URL", "http://localhost:11434"),
                string.Empty),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };

        var model = GetArgValue(args, "--model") ?? defaultModel;
        var apiKey = string.IsNullOrEmpty(keyEnvName) ? string.Empty : GetSetting(keyEnvName);

        var tempRaw = GetSetting("LLM_TEMPERATURE", "0.0");
        if (!double.TryParse(tempRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var temperature) ||
            temperature < 0.0 || temperature > 2.0)
        {
            temperature = 0.0;
        }

        var timeoutRaw = GetSetting("LLM_TIMEOUT_SECONDS", "30");
        if (!int.TryParse(timeoutRaw, out var timeoutSeconds) || timeoutSeconds <= 0)
            timeoutSeconds = 30;

        var faqPath = GetArgValue(args, "--faq") ?? GetSetting("FAQ_PATH", "data/faq.json");

        return new BotConfig(
            Provider: provider,
            Model: model,
            BaseUrl: defaultBaseUrl.TrimEnd('/'),
            ApiKey: apiKey,
            Temperature: temperature,
            TimeoutSeconds: timeoutSeconds,
            FaqPath: faqPath);
    }

    public static LlmProvider ParseProvider(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "groq" => LlmProvider.Groq,
            "gemini" or "google" => LlmProvider.Gemini,
            "ollama" or "local" => LlmProvider.Ollama,
            _ => throw new ArgumentException(
                $"المزود غير مدعوم: '{value}'. القيم المتاحة: groq, gemini, ollama.")
        };
    }

    public static string? GetArgValue(string[] args, string flag)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }

        return null;
    }

    public static bool HasFlag(string[] args, string flag)
    {
        return args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
    }

    internal static Dictionary<string, string> LoadDotEnv(string startDirectory)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var envFile = FindFileUpwards(startDirectory, ".env");
        if (envFile is null)
            return result;

        foreach (var rawLine in File.ReadAllLines(envFile))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var equalsIdx = line.IndexOf('=');
            if (equalsIdx <= 0)
                continue;

            var key = line[..equalsIdx].Trim();
            var value = line[(equalsIdx + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) ||
                 (value.StartsWith('\'') && value.EndsWith('\''))))
            {
                value = value[1..^1];
            }

            result[key] = value;
        }

        return result;
    }

    private static string? FindFileUpwards(string startDirectory, string fileName)
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, fileName);
            if (File.Exists(candidate))
                return candidate;

            dir = dir.Parent;
        }

        return null;
    }
}
