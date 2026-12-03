using System.Text;
using AlShifaFaqBot.Cli.Configuration;
using AlShifaFaqBot.Cli.Services;

if (OperatingSystem.IsWindows())
{
    Console.InputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
}

try
{
    var config = BotConfigLoader.Load(args);
    var faqDocument = FaqRepository.Load(config.FaqPath);

    using var httpClient = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds)
    };

    var llmClient = new HttpLlmClient(httpClient, config);
    var botService = new FaqBotService(faqDocument, llmClient, config);

    if (BotConfigLoader.HasFlag(args, "--eval"))
    {
        Console.WriteLine($"جاري تشغيل اختبار الـ 5 أسئلة على {config.Provider} ({config.Model})...\n");
        var runner = new EvalRunner(botService);
        var results = await runner.RunAsync();
        var markdown = EvalRunner.FormatMarkdownReport(config.Provider, config.Model, results);
        Console.WriteLine(markdown);

        var outPath = BotConfigLoader.GetArgValue(args, "--eval-out");
        if (!string.IsNullOrWhiteSpace(outPath))
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            await File.WriteAllTextAsync(outPath, markdown, Encoding.UTF8);
            Console.WriteLine($"تم حفظ التقرير في: {outPath}");
        }

        return results.All(r => r.Passed) ? 0 : 1;
    }

    var singleQuestion = BotConfigLoader.GetArgValue(args, "--question");
    if (!string.IsNullOrWhiteSpace(singleQuestion))
    {
        var reply = await botService.AskAsync(singleQuestion);
        Console.WriteLine(reply.Answer);
        return 0;
    }

    Console.WriteLine("=================================================");
    Console.WriteLine($"  بوت {faqDocument.CenterName} — {faqDocument.City}");
    Console.WriteLine($"  المزود النشط: {config.Provider} | النموذج: {config.Model}");
    Console.WriteLine("  اكتب سؤالك بالعربي، أو اكتب 'خروج' للإنهاء.");
    Console.WriteLine("=================================================\n");

    while (true)
    {
        Console.Write("أنت: ");
        var input = Console.ReadLine();
        if (input is null)
            break;

        var trimmed = input.Trim();
        if (trimmed.Equals("خروج", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("quit", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("شكراً لتواصلك مع مركز الشفاء الطبي. مع السلامة!");
            break;
        }

        if (string.IsNullOrWhiteSpace(trimmed))
            continue;

        try
        {
            var reply = await botService.AskAsync(trimmed);
            Console.WriteLine($"البوت: {reply.Answer}");
            Console.WriteLine($"       [المصدر: {(reply.Found ? $"FAQ #{reply.MatchedFaqId}" : "خارج الملف")} | التوكنز: {reply.Usage.InputTokens}+{reply.Usage.OutputTokens} | {reply.LatencyMs}ms]\n");
        }
        catch (Exception ex) when (ex is ArgumentException or LlmProviderException)
        {
            Console.WriteLine($"تنبيه: {ex.Message}\n");
        }
    }

    return 0;
}
catch (Exception ex) when (ex is ArgumentException or FileNotFoundException or InvalidDataException or LlmProviderException)
{
    Console.Error.WriteLine($"خطأ: {ex.Message}");
    return 1;
}
