using System.Net;
using System.Text;
using AlShifaFaqBot.Cli.Configuration;
using AlShifaFaqBot.Cli.Models;
using AlShifaFaqBot.Cli.Services;
using FluentAssertions;
using Xunit;

namespace AlShifaFaqBot.Tests;

public sealed class LlmClientTests
{
    [Fact]
    public async Task CompleteAsync_Groq_SendsBearerHeaderAndParsesUsage()
    {
        var handler = new FakeHandler(_ => JsonResponse("""
            {
              "choices": [{"message": {"content": "{\"found\":true,\"matched_faq_id\":1,\"answer\":\"أهلاً\"}"}}],
              "usage": {"prompt_tokens": 900, "completion_tokens": 35, "total_tokens": 935}
            }
            """));

        var config = new BotConfig(LlmProvider.Groq, "llama-3.3-70b-versatile", "https://api.groq.com/openai/v1", "gsk_test", 0.0, 30, "data/faq.json");
        using var http = new HttpClient(handler);
        var sut = new HttpLlmClient(http, config);

        var result = await sut.CompleteAsync(new LlmCompletionRequest("sys", "usr", 0.0, config.Model), CancellationToken.None);

        handler.Requests[0].RequestUri!.ToString().Should().Be("https://api.groq.com/openai/v1/chat/completions");
        handler.Requests[0].Headers.Authorization!.Scheme.Should().Be("Bearer");
        handler.Requests[0].Headers.Authorization!.Parameter.Should().Be("gsk_test");
        result.Usage.InputTokens.Should().Be(900);
        result.Usage.OutputTokens.Should().Be(35);
    }

    [Fact]
    public async Task CompleteAsync_Gemini_SendsApiKeyInHeaderAndParsesUsageMetadata()
    {
        var handler = new FakeHandler(_ => JsonResponse("""
            {
              "candidates": [{"content": {"parts": [{"text": "{\"found\":false,\"matched_faq_id\":null,\"answer\":\"غير متوفر\"}"}]}}],
              "usageMetadata": {"promptTokenCount": 820, "candidatesTokenCount": 28, "totalTokenCount": 848}
            }
            """));

        var config = new BotConfig(LlmProvider.Gemini, "gemini-2.5-flash", "https://generativelanguage.googleapis.com/v1beta", "gem_test", 0.0, 30, "data/faq.json");
        using var http = new HttpClient(handler);
        var sut = new HttpLlmClient(http, config);

        var result = await sut.CompleteAsync(new LlmCompletionRequest("sys", "usr", 0.0, config.Model), CancellationToken.None);

        var req = handler.Requests[0];
        req.RequestUri!.ToString().Should().Be("https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent");
        req.RequestUri!.Query.Should().BeEmpty();
        req.Headers.GetValues("x-goog-api-key").Should().ContainSingle().Which.Should().Be("gem_test");
        result.Usage.InputTokens.Should().Be(820);
        result.Usage.OutputTokens.Should().Be(28);
    }

    [Fact]
    public async Task CompleteAsync_Ollama_ParsesMessageAndEvalCounts()
    {
        var handler = new FakeHandler(_ => JsonResponse("""
            {
              "message": {"content": "{\"found\":true,\"matched_faq_id\":2,\"answer\":\"صنعاء\"}"},
              "prompt_eval_count": 780,
              "eval_count": 30
            }
            """));

        var config = new BotConfig(LlmProvider.Ollama, "qwen2.5:7b", "http://localhost:11434", "", 0.0, 30, "data/faq.json");
        using var http = new HttpClient(handler);
        var sut = new HttpLlmClient(http, config);

        var result = await sut.CompleteAsync(new LlmCompletionRequest("sys", "usr", 0.0, config.Model), CancellationToken.None);

        handler.Requests[0].RequestUri!.ToString().Should().Be("http://localhost:11434/api/chat");
        result.Usage.TotalTokens.Should().Be(810);
    }

    [Fact]
    public async Task CompleteAsync_ThrowsImmediately_WhenCloudApiKeyMissing()
    {
        var handler = new FakeHandler(_ => JsonResponse("{}"));
        var config = new BotConfig(LlmProvider.Groq, "llama-3.3-70b-versatile", "https://api.groq.com/openai/v1", "", 0.0, 30, "data/faq.json");
        using var http = new HttpClient(handler);
        var sut = new HttpLlmClient(http, config);

        var act = () => sut.CompleteAsync(new LlmCompletionRequest("sys", "usr", 0.0, config.Model), CancellationToken.None);

        await act.Should().ThrowAsync<LlmProviderException>().WithMessage("*GROQ_API_KEY*");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task CompleteAsync_RetriesOn429_AndSucceeds()
    {
        var calls = 0;
        var handler = new FakeHandler(_ =>
        {
            calls++;
            return calls == 1
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("rate limited") }
                : JsonResponse("""{"choices":[{"message":{"content":"{\"found\":false,\"matched_faq_id\":null,\"answer\":\"ok\"}"}}]}""");
        });

        var config = new BotConfig(LlmProvider.Groq, "llama-3.3-70b-versatile", "https://api.groq.com/openai/v1", "gsk_test", 0.0, 30, "data/faq.json");
        using var http = new HttpClient(handler);
        var sut = new HttpLlmClient(http, config);

        var result = await sut.CompleteAsync(new LlmCompletionRequest("sys", "usr", 0.0, config.Model), CancellationToken.None);

        calls.Should().Be(2);
        result.RawText.Should().Contain("ok");
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public List<HttpRequestMessage> Requests { get; } = [];

        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(_responder(request));
        }
    }
}
