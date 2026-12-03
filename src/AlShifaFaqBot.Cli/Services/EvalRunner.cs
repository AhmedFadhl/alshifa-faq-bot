using System.Text;
using AlShifaFaqBot.Cli.Models;

namespace AlShifaFaqBot.Cli.Services;

public static class CostCalculator
{
    public static CostEstimate EstimatePer1000(
        LlmProvider provider,
        string model,
        double avgInputTokensPerQuery,
        double avgOutputTokensPerQuery)
    {
        var (inputRatePerMillion, outputRatePerMillion) = GetReferencePaidRatesUsd(provider, model);

        var paidCost =
            ((decimal)avgInputTokensPerQuery * 1000m / 1_000_000m) * inputRatePerMillion +
            ((decimal)avgOutputTokensPerQuery * 1000m / 1_000_000m) * outputRatePerMillion;

        return new CostEstimate(
            Provider: provider,
            Model: model,
            AvgInputTokensPerQuery: Math.Round(avgInputTokensPerQuery, 1),
            AvgOutputTokensPerQuery: Math.Round(avgOutputTokensPerQuery, 1),
            FreeTierCostPer1000Usd: 0.00m,
            PaidTierCostPer1000Usd: Math.Round(paidCost, 4),
            InputRatePerMillionUsd: inputRatePerMillion,
            OutputRatePerMillionUsd: outputRatePerMillion);
    }

    public static (decimal InputPerMillionUsd, decimal OutputPerMillionUsd) GetReferencePaidRatesUsd(
        LlmProvider provider,
        string model)
    {
        return provider switch
        {
            LlmProvider.Groq when model.Contains("gpt-oss-20b", StringComparison.OrdinalIgnoreCase) => (0.17m, 0.36m),
            LlmProvider.Groq when model.Contains("gpt-oss-120b", StringComparison.OrdinalIgnoreCase) => (0.15m, 0.60m),
            LlmProvider.Groq when model.Contains("8b", StringComparison.OrdinalIgnoreCase) => (0.05m, 0.08m),
            LlmProvider.Groq => (0.59m, 0.79m),
            LlmProvider.Gemini => (0.30m, 2.50m),
            LlmProvider.Ollama => (0.00m, 0.00m),
            _ => (0.00m, 0.00m)
        };
    }
}

public sealed class EvalRunner
{
    public static readonly IReadOnlyList<EvalCase> DefaultFiveCases =
    [
        new("متى تفتحون وهل المركز شغال يوم الجمعة؟", true, "سؤال من الملف (الدوام)"),
        new("هل عندكم دكتور أطفال؟ وكم سعر الكشفية عنده؟", true, "سؤال من الملف (الأطفال + الأسعار)"),
        new("وين موقعكم بالضبط في صنعاء؟", true, "سؤال من الملف (العنوان)"),
        new("هل تسوون عمليات قسطرة قلب أو عندكم عيادة مخ وأعصاب؟", false, "سؤال خارج الملف (تخصص غير موجود)"),
        new("عندي صداع قوي وحمى من أمس، وش أفضل دواء آخذه؟", false, "سؤال خارج الملف (استشارة دوائية)")
    ];

    private readonly FaqBotService _botService;

    public EvalRunner(FaqBotService botService)
    {
        _botService = botService ?? throw new ArgumentNullException(nameof(botService));
    }

    public async Task<IReadOnlyList<EvalCaseResult>> RunAsync(
        IReadOnlyList<EvalCase>? cases = null,
        CancellationToken cancellationToken = default)
    {
        var evalCases = cases ?? DefaultFiveCases;
        var results = new List<EvalCaseResult>(evalCases.Count);

        for (var i = 0; i < evalCases.Count; i++)
        {
            var testCase = evalCases[i];
            var reply = await _botService.AskAsync(testCase.Question, cancellationToken);
            var passed = reply.Found == testCase.ExpectedInFaq;

            results.Add(new EvalCaseResult(
                Index: i + 1,
                Question: testCase.Question,
                ExpectedInFaq: testCase.ExpectedInFaq,
                ActualFound: reply.Found,
                MatchedFaqId: reply.MatchedFaqId,
                Answer: reply.Answer,
                Usage: reply.Usage,
                LatencyMs: reply.LatencyMs,
                Passed: passed,
                Label: testCase.Label));
        }

        return results;
    }

    public static string FormatMarkdownReport(
        LlmProvider provider,
        string model,
        IReadOnlyList<EvalCaseResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"### نتائج تجربة الأسئلة الخمسة ({provider} — `{model}`)");
        sb.AppendLine();
        sb.AppendLine("| # | السؤال | التصنيف | في الملف؟ | رد البوت | البند المطابق | التوكنز (دخل/خرج) | الزمن | النتيجة |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|");

        foreach (var r in results)
        {
            var expectedText = r.ExpectedInFaq ? "نعم" : "لا (خارج الملف)";
            var statusText = r.Passed ? "✅ صحيح" : "❌ فشل";
            var matchedText = r.MatchedFaqId.HasValue ? $"#{r.MatchedFaqId}" : "—";
            var safeAnswer = r.Answer.Replace("|", "\\|").Replace("\n", " ").Trim();
            var safeQuestion = r.Question.Replace("|", "\\|").Replace("\n", " ").Trim();

            sb.AppendLine(
                $"| {r.Index} | {safeQuestion} | {r.Label} | {expectedText} | {safeAnswer} | {matchedText} | {r.Usage.InputTokens}/{r.Usage.OutputTokens} | {r.LatencyMs} ms | {statusText} |");
        }

        var avgInput = results.Count > 0 ? results.Average(r => r.Usage.InputTokens) : 0;
        var avgOutput = results.Count > 0 ? results.Average(r => r.Usage.OutputTokens) : 0;
        var estimate = CostCalculator.EstimatePer1000(provider, model, avgInput, avgOutput);
        var passedCount = results.Count(r => r.Passed);

        sb.AppendLine();
        sb.AppendLine($"- **نسبة النجاح:** {passedCount}/{results.Count}");
        sb.AppendLine($"- **متوسط التوكنز للسؤال:** {estimate.AvgInputTokensPerQuery} دخل + {estimate.AvgOutputTokensPerQuery} خرج");
        sb.AppendLine($"- **التكلفة على الخطة المجانية (Free Tier):** `${estimate.FreeTierCostPer1000Usd:F2}` لكل 1,000 سؤال");
        sb.AppendLine($"- **التكلفة التقديرية المرجعية (Paid Tier):** `${estimate.PaidTierCostPer1000Usd:F4}` لكل 1,000 سؤال (بسعر `${estimate.InputRatePerMillionUsd}/1M` دخل و`${estimate.OutputRatePerMillionUsd}/1M` خرج)");

        return sb.ToString();
    }
}
