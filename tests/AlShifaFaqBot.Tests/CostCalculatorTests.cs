using AlShifaFaqBot.Cli.Configuration;
using AlShifaFaqBot.Cli.Models;
using AlShifaFaqBot.Cli.Services;
using FluentAssertions;
using Xunit;

namespace AlShifaFaqBot.Tests;

public sealed class CostCalculatorTests
{
    [Fact]
    public void EstimatePer1000_Groq_ComputesExactFreeAndPaidReferenceCosts()
    {
        var estimate = CostCalculator.EstimatePer1000(
            LlmProvider.Groq,
            "openai/gpt-oss-20b",
            avgInputTokensPerQuery: 1000,
            avgOutputTokensPerQuery: 100);

        estimate.FreeTierCostPer1000Usd.Should().Be(0.00m);
        // 1.0M * $0.17 + 0.1M * $0.36 = $0.17 + $0.036 = $0.206
        estimate.PaidTierCostPer1000Usd.Should().Be(0.2060m);
    }

    [Fact]
    public void EstimatePer1000_GeminiFlash_ComputesExactFreeAndPaidReferenceCosts()
    {
        var estimate = CostCalculator.EstimatePer1000(
            LlmProvider.Gemini,
            "gemini-3.5-flash-lite",
            avgInputTokensPerQuery: 1000,
            avgOutputTokensPerQuery: 100);

        estimate.FreeTierCostPer1000Usd.Should().Be(0.00m);
        // 1.0M * $0.30 + 0.1M * $2.50 = $0.30 + $0.25 = $0.55
        estimate.PaidTierCostPer1000Usd.Should().Be(0.5500m);
    }

    [Fact]
    public void BotConfigLoader_AppliesDotEnvAndCliOverrides()
    {
        var tempDir = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(tempDir.FullName, ".env"), """
                LLM_PROVIDER=groq
                GEMINI_API_KEY="my-secret"
                LLM_TEMPERATURE=0.1
                """);

            var config = BotConfigLoader.Load(
                ["--provider", "gemini", "--model", "gemini-2.5-flash"],
                workingDirectory: tempDir.FullName,
                environmentOverrides: new Dictionary<string, string?>
                {
                    ["LLM_PROVIDER"] = null,
                    ["GEMINI_API_KEY"] = null
                });

            config.Provider.Should().Be(LlmProvider.Gemini);
            config.Model.Should().Be("gemini-2.5-flash");
            config.ApiKey.Should().Be("my-secret");
            config.Temperature.Should().Be(0.1);
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }
}
