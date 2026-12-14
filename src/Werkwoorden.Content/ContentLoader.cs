using System.Text.Json;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Content.Dto;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>Thrown when a content file cannot be read. The message names the file and the record id.</summary>
public sealed class ContentException(string message, Exception? inner = null) : Exception(message, inner);

internal static class ContentLoader
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static ContentStore Load(string dataDirectory)
    {
        if (!Directory.Exists(dataDirectory))
        {
            throw new ContentException($"Content directory not found: {dataDirectory}");
        }

        var verbs = ReadJson<List<VerbDto>>(dataDirectory, "verbs.json")
            .Select(dto => dto.ToVerb())
            .OrderBy(v => v.FrequencyRank)
            .ToList();
        var themes = ReadJson<List<ThemeDto>>(dataDirectory, "themes.json")
            .Select(dto => dto.ToTheme())
            .ToList();

        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var translationDir = Path.Combine(dataDirectory, "translations");
        if (Directory.Exists(translationDir))
        {
            foreach (var file in Directory.GetFiles(translationDir, "*.json").Order(StringComparer.Ordinal))
            {
                var language = Path.GetFileNameWithoutExtension(file);
                translations[language] = ReadJson<Dictionary<string, string>>(translationDir, Path.GetFileName(file));
            }
        }

        var (uitleg, uitlegTranslations) = LoadUitleg(Path.Combine(dataDirectory, "uitleg"));

        var sources = new Dictionary<string, string>(StringComparer.Ordinal);
        var sentences = LoadFolder<SentenceDto>(dataDirectory, "sentences")
            .Select(x =>
            {
                var sentence = x.Item.ToSentence(x.File);
                sources.TryAdd(sentence.Id, x.File);
                return sentence;
            })
            .ToList();

        var texts = LoadFolder<TextDto>(dataDirectory, "texts")
            .Select(x =>
            {
                var text = x.Item.ToText(x.File);
                sources.TryAdd(text.Id, x.File);
                return text;
            })
            .ToList();

        var feedback = File.Exists(Path.Combine(dataDirectory, "feedback.json"))
            ? ReadJson<Dictionary<string, Dictionary<string, string>>>(dataDirectory, "feedback.json")
            : [];

        return new ContentStore(new ContentData
        {
            DataDirectory = dataDirectory,
            Verbs = verbs,
            Themes = themes,
            Translations = translations,
            Sentences = sentences,
            Texts = texts,
            SourceFiles = sources,
            Feedback = feedback.ToDictionary(
                kv => kv.Key,
                kv => (IReadOnlyDictionary<string, string>)kv.Value,
                StringComparer.Ordinal),
            Uitleg = uitleg,
            UitlegTranslations = uitlegTranslations,
        });
    }

    private static (List<UitlegSection>, List<UitlegTranslation>) LoadUitleg(string directory)
    {
        var sections = new List<UitlegSection>();
        var translations = new List<UitlegTranslation>();
        if (!Directory.Exists(directory))
        {
            return (sections, translations);
        }

        foreach (var languageDir in Directory.GetDirectories(directory).Order(StringComparer.Ordinal))
        {
            var language = Path.GetFileName(languageDir);
            foreach (var file in Directory.GetFiles(languageDir, "*.md").Order(StringComparer.Ordinal))
            {
                var slug = Path.GetFileNameWithoutExtension(file);
                var name = $"uitleg/{language}/{slug}.md";
                var (fields, body) = FrontMatter.Parse(File.ReadAllText(file), name);
                var title = FrontMatter.Required(fields, "title", name);
                if (language == "nl")
                {
                    sections.Add(new UitlegSection(
                        slug, title,
                        FrontMatter.RequiredInt(fields, "order", name),
                        FrontMatter.RequiredInt(fields, "version", name),
                        body));
                }
                else
                {
                    translations.Add(new UitlegTranslation(
                        slug, language, title,
                        FrontMatter.RequiredInt(fields, "source-version", name),
                        FrontMatter.Required(fields, "reviewed-by", name),
                        body));
                }
            }
        }

        return (sections.OrderBy(s => s.Order).ToList(), translations);
    }

    /// <summary>Reads every *.json array in a folder; each item comes with its file name for error messages.</summary>
    private static IEnumerable<(T Item, string File)> LoadFolder<T>(string dataDirectory, string folder)
    {
        var directory = Path.Combine(dataDirectory, folder);
        if (!Directory.Exists(directory))
        {
            yield break;
        }

        foreach (var file in Directory.GetFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            var name = $"{folder}/{Path.GetFileName(file)}";
            foreach (var item in ReadJson<List<T>>(directory, Path.GetFileName(file)))
            {
                yield return (item, name);
            }
        }
    }

    internal static T ReadJson<T>(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            throw new ContentException($"{fileName}: file not found.");
        }

        T? result;
        try
        {
            using var stream = File.OpenRead(path);
            result = JsonSerializer.Deserialize<T>(stream, Json);
        }
        catch (JsonException ex)
        {
            throw new ContentException($"{fileName}: invalid JSON at line {ex.LineNumber + 1}: {ex.Message}", ex);
        }
        catch (ContentException ex)
        {
            // Thrown while converting a record (e.g. a bad enum value): add the file name once.
            throw new ContentException($"{fileName}: {ex.Message}", ex);
        }

        return result ?? throw new ContentException($"{fileName}: file is empty.");
    }

    internal static T ParseEnum<T>(string? value, string id, string field)
        where T : struct, Enum =>
        // Names only: Enum.TryParse also accepts numbers ("7") and lists ("a, b") that are no member.
        !string.IsNullOrEmpty(value) && char.IsLetter(value[0]) && value.All(char.IsLetterOrDigit)
            && Enum.TryParse<T>(value, ignoreCase: true, out var result) && Enum.IsDefined(result)
            ? result
            : throw new ContentException($"'{id}': invalid {field} '{value}'.");
}
