using System.Text;
using System.Text.Json;
using AlShifaFaqBot.Cli.Models;

namespace AlShifaFaqBot.Cli.Services;

public static class FaqRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static FaqDocument Load(string configuredPath, string? baseDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configuredPath);

        var resolvedPath = ResolvePath(configuredPath, baseDirectory);
        var json = File.ReadAllText(resolvedPath, Encoding.UTF8);
        var document = JsonSerializer.Deserialize<FaqDocument>(json, JsonOptions)
            ?? throw new InvalidDataException($"تعذر قراءة ملف الأسئلة الشائعة: {resolvedPath}");

        Validate(document);
        return document;
    }

    public static void Validate(FaqDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (string.IsNullOrWhiteSpace(document.CenterName))
            throw new InvalidDataException("حقل centerName مطلوب في ملف الأسئلة الشائعة.");

        if (string.IsNullOrWhiteSpace(document.ContactPhone))
            throw new InvalidDataException("حقل contactPhone مطلوب في ملف الأسئلة الشائعة.");

        if (document.Items is null || document.Items.Count < 10)
            throw new InvalidDataException("يجب أن يحتوي ملف الأسئلة الشائعة على 10 أسئلة وأجوبة على الأقل.");

        var seenIds = new HashSet<int>();
        foreach (var item in document.Items)
        {
            if (item.Id <= 0 || !seenIds.Add(item.Id))
                throw new InvalidDataException($"معرّف السؤال غير صالح أو مكرر: {item.Id}");

            if (string.IsNullOrWhiteSpace(item.Question) || string.IsNullOrWhiteSpace(item.Answer))
                throw new InvalidDataException($"السؤال أو الإجابة فارغة في البند رقم {item.Id}.");
        }
    }

    public static string BuildDefaultRefusal(FaqDocument document)
    {
        var landlinePart = string.IsNullOrWhiteSpace(document.LandlinePhone)
            ? string.Empty
            : $" أو الهاتف الثابت: {document.LandlinePhone}";

        return $"ما عندي معلومة، تواصل معنا على الرقم: {document.ContactPhone}{landlinePart}.";
    }

    public static string FormatKnowledgeBlock(FaqDocument document)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"اسم المركز: {document.CenterName} ({document.City})");
        sb.AppendLine($"العنوان: {document.Address}");
        sb.AppendLine($"رقم التواصل: {document.ContactPhone} | الهاتف الثابت: {document.LandlinePhone}");
        sb.AppendLine();
        sb.AppendLine("قائمة الأسئلة الشائعة المعتمدة:");

        foreach (var item in document.Items)
        {
            sb.AppendLine($"[ID: {item.Id}] ({item.Category})");
            sb.AppendLine($"س: {item.Question}");
            sb.AppendLine($"ج: {item.Answer}");
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static string ResolvePath(string configuredPath, string? baseDirectory)
    {
        if (Path.IsPathRooted(configuredPath) && File.Exists(configuredPath))
            return configuredPath;

        var cwdCandidate = Path.GetFullPath(configuredPath);
        if (File.Exists(cwdCandidate))
            return cwdCandidate;

        var appBase = baseDirectory ?? AppContext.BaseDirectory;
        var baseCandidate = Path.Combine(appBase, configuredPath);
        if (File.Exists(baseCandidate))
            return baseCandidate;

        throw new FileNotFoundException(
            $"لم يتم العثور على ملف الأسئلة الشائعة '{configuredPath}'.",
            configuredPath);
    }
}
