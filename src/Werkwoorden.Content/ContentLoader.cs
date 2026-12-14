using System.Text.Json;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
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

        return new ContentStore(dataDirectory, verbs, themes, translations)
        {
            Sentences = sentences,
            Texts = texts,
            SourceFiles = sources,
            Feedback = new FeedbackTexts(feedback.ToDictionary(
                kv => kv.Key,
                kv => (IReadOnlyDictionary<string, string>)kv.Value,
                StringComparer.Ordinal)),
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

    private sealed class SentenceDto
    {
        public string? Id { get; set; }
        public string? Verb { get; set; }
        public string? Tense { get; set; }
        public string? Subject { get; set; }
        public bool Inverted { get; set; }
        public string? Text { get; set; }
        public List<List<string>>? Answers { get; set; }
        public string? Level { get; set; }

        public Sentence ToSentence(string file)
        {
            var id = Id ?? throw new ContentException($"{file}: a sentence without id.");
            if (!Domain.Grammar.Subject.TryParsePerson(Subject, out var person))
            {
                throw new ContentException($"{file}: '{id}': invalid subject '{Subject}'.");
            }

            return new Sentence
            {
                Id = id,
                VerbId = Verb ?? throw new ContentException($"{file}: '{id}': no verb."),
                Tense = ParseEnum<Tense>(Tense, $"{file}: '{id}'", "tense"),
                Subject = new Subject(person, Inverted),
                Text = Text ?? string.Empty,
                Answers = (Answers ?? []).Select(a => (IReadOnlyList<string>)a).ToList(),
                Level = Level is null ? Domain.Verbs.Level.A2 : ParseEnum<Level>(Level, $"{file}: '{id}'", "level"),
            };
        }
    }

    private sealed class GapDto
    {
        public string? Verb { get; set; }
        public string? Tense { get; set; }
        public string? Subject { get; set; }
        public bool Inverted { get; set; }
        public List<List<string>>? Answers { get; set; }
    }

    private sealed class TextDto
    {
        public string? Id { get; set; }
        public string? Theme { get; set; }
        public string? Level { get; set; }
        public string? Title { get; set; }
        public string? Text { get; set; }
        public List<GapDto>? Gaps { get; set; }

        public InvullenText ToText(string file)
        {
            var id = Id ?? throw new ContentException($"{file}: a text without id.");
            var gaps = new List<TextGap>();
            var field = 0;
            foreach (var (gap, index) in (Gaps ?? []).Select((g, i) => (g, i)))
            {
                var where = $"{file}: '{id}' gap {index + 1}";
                if (!Domain.Grammar.Subject.TryParsePerson(gap.Subject, out var person))
                {
                    throw new ContentException($"{where}: invalid subject '{gap.Subject}'.");
                }

                var answers = (gap.Answers ?? []).Select(a => (IReadOnlyList<string>)a).ToList();
                gaps.Add(new TextGap
                {
                    VerbId = gap.Verb ?? throw new ContentException($"{where}: no verb."),
                    Tense = ParseEnum<Tense>(gap.Tense, where, "tense"),
                    Subject = new Subject(person, gap.Inverted),
                    Answers = answers,
                    FirstField = field,
                });
                field += answers.Count;
            }

            return new InvullenText
            {
                Id = id,
                Theme = Theme ?? string.Empty,
                Level = ParseEnum<Level>(Level, $"{file}: '{id}'", "level"),
                Title = Title ?? string.Empty,
                Text = Text ?? string.Empty,
                Gaps = gaps,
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
