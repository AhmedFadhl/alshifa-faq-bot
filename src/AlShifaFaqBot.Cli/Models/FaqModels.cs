namespace AlShifaFaqBot.Cli.Models;

public enum LlmProvider
{
    Groq,
    Gemini,
    Ollama
}

public sealed record FaqItem(
    int Id,
    string Category,
    string Question,
    string Answer);

public sealed record FaqDocument(
    string CenterName,
    string City,
    string ContactPhone,
    string LandlinePhone,
    string Address,
    IReadOnlyList<FaqItem> Items);

public sealed record TokenUsage(
    int InputTokens,
    int OutputTokens,
    int TotalTokens)
{
    public static readonly TokenUsage Zero = new(0, 0, 0);
}

public sealed record LlmCompletionRequest(
    string SystemPrompt,
    string UserPrompt,
    double Temperature,
    string Model);

public sealed record LlmCompletionResult(
    string RawText,
    TokenUsage Usage,
    string ModelUsed,
    LlmProvider Provider,
    long LatencyMs);

public sealed record BotReply(
    bool Found,
    int? MatchedFaqId,
    string Answer,
    string RawModelOutput,
    TokenUsage Usage,
    string ModelUsed,
    LlmProvider Provider,
    long LatencyMs,
    bool TriggeredSafetyFallback);

public sealed record EvalCase(
    string Question,
    bool ExpectedInFaq,
    string Label);

public sealed record EvalCaseResult(
    int Index,
    string Question,
    bool ExpectedInFaq,
    bool ActualFound,
    int? MatchedFaqId,
    string Answer,
    TokenUsage Usage,
    long LatencyMs,
    bool Passed,
    string Label);

public sealed record CostEstimate(
    LlmProvider Provider,
    string Model,
    double AvgInputTokensPerQuery,
    double AvgOutputTokensPerQuery,
    decimal FreeTierCostPer1000Usd,
    decimal PaidTierCostPer1000Usd,
    decimal InputRatePerMillionUsd,
    decimal OutputRatePerMillionUsd);
