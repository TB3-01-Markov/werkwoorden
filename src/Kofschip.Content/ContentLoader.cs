using System.Text.Json;
using Kofschip.Domain.Verbs;

namespace Kofschip.Content;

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

        return new ContentStore(dataDirectory, verbs, themes, translations)
        {
            Uitleg = uitleg,
            UitlegTranslations = uitlegTranslations,
        };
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

    internal static T ReadJson<T>(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            throw new ContentException($"{fileName}: file not found.");
        }

        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Json) ?? throw new ContentException($"{fileName}: file is empty.");
        }
        catch (JsonException ex)
        {
            throw new ContentException($"{fileName}: invalid JSON at line {ex.LineNumber + 1}: {ex.Message}", ex);
        }
        catch (ContentException ex)
        {
            throw new ContentException($"{fileName}: {ex.Message}", ex);
        }
    }

    private sealed class VerbDto
    {
        public string? Id { get; set; }
        public string? ImperfectSingular { get; set; }
        public string? ImperfectPlural { get; set; }
        public string? Participle { get; set; }
        public List<string>? Auxiliary { get; set; }
        public string? Type { get; set; }
        public string? SeparablePrefix { get; set; }
        public bool Reflexive { get; set; }
        public int FrequencyRank { get; set; }
        public string? Level { get; set; }
        public List<string>? Themes { get; set; }
        public string? Icon { get; set; }
        public string? Example { get; set; }

        public Verb ToVerb()
        {
            var id = Id ?? throw new ContentException("verbs.json: a verb without id.");
            return new Verb
            {
                Id = id,
                ImperfectSingular = ImperfectSingular ?? string.Empty,
                ImperfectPlural = ImperfectPlural ?? string.Empty,
                Participle = Participle ?? string.Empty,
                Auxiliaries = (Auxiliary ?? []).Select(a => ParseEnum<Auxiliary>(a, id, "auxiliary")).ToList(),
                Type = ParseEnum<VerbType>(Type, id, "type"),
                SeparablePrefix = string.IsNullOrWhiteSpace(SeparablePrefix) ? null : SeparablePrefix,
                Reflexive = Reflexive,
                FrequencyRank = FrequencyRank,
                Level = ParseEnum<Level>(Level, id, "level"),
                Themes = Themes ?? [],
                Icon = string.IsNullOrWhiteSpace(Icon) ? null : Icon,
                Example = Example ?? string.Empty,
            };
        }
    }

    private sealed class ThemeDto
    {
        public string? Id { get; set; }
        public Dictionary<string, string>? Names { get; set; }

        public Theme ToTheme() => new()
        {
            Id = Id ?? throw new ContentException("themes.json: a theme without id."),
            Names = Names ?? [],
        };
    }

    internal static T ParseEnum<T>(string? value, string id, string field)
        where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var result)
            ? result
            : throw new ContentException($"'{id}': invalid {field} '{value}'.");
}
