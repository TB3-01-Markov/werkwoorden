using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>
/// All site content (verbs, themes, translations …) loaded from the JSON files in <c>Data/</c>
/// and kept in memory. Content is read-only after loading.
/// </summary>
public sealed class ContentStore
{
    /// <summary>Languages that verb translations exist for (MVP).</summary>
    public static readonly IReadOnlyList<string> TranslationLanguages = ["en", "fr", "de", "es", "ru", "uk"];

    private readonly Dictionary<string, Verb> _verbsById;
    private readonly Dictionary<string, Theme> _themesById;
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _translations;
    private readonly Dictionary<string, IReadOnlyList<Verb>> _verbsByTheme;

    /// <summary>Builds the in-memory store and its indexes from raw content.</summary>
    public ContentStore(ContentData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Data = data;
        _translations = data.Translations;
        // Tolerant indexes: a duplicate id must not throw here, before ContentValidator can report it
        // with its file name. Lookups ignore case, so the validator checks duplicates the same way.
        _verbsById = data.Verbs.GroupBy(v => v.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        _themesById = data.Themes.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        _verbsByTheme = _themesById.Keys.ToDictionary(
            id => id,
            id => (IReadOnlyList<Verb>)data.Verbs.Where(v => v.Themes.Contains(id, StringComparer.OrdinalIgnoreCase)).ToList(),
            StringComparer.OrdinalIgnoreCase);
        Feedback = new FeedbackTexts(data.Feedback);
        SearchIndex = new VerbSearchIndex(data.Verbs, v => _translations.Values
            .Select(map => map.GetValueOrDefault(v.Id))
            .OfType<string>());
    }

    /// <summary>The raw content this store was built from.</summary>
    public ContentData Data { get; }

    public string DataDirectory => Data.DataDirectory;

    /// <summary>All verbs, ordered by frequency rank.</summary>
    public IReadOnlyList<Verb> Verbs => Data.Verbs;

    public IReadOnlyList<Theme> Themes => Data.Themes;

    /// <summary>Search over all forms and all translations.</summary>
    public VerbSearchIndex SearchIndex { get; }

    public static string DefaultDataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    /// <summary>Reads all content files from <paramref name="dataDirectory"/>.</summary>
    public static ContentStore Load(string? dataDirectory = null) =>
        ContentLoader.Load(dataDirectory ?? DefaultDataDirectory);

    public Verb? FindVerb(string id) => _verbsById.GetValueOrDefault(id.Trim());

    public Theme? FindTheme(string id) => _themesById.GetValueOrDefault(id.Trim());

    /// <summary>The verbs of a theme in frequency order; computed once (content does not change).</summary>
    public IReadOnlyList<Verb> VerbsOfTheme(string themeId) => _verbsByTheme.GetValueOrDefault(themeId.Trim()) ?? [];

    /// <summary>Translation of a verb in <paramref name="language"/>; falls back to English.</summary>
    public string Translation(string verbId, string language)
    {
        if (_translations.TryGetValue(language, out var map) && map.TryGetValue(verbId, out var text))
        {
            return text;
        }

        return _translations.TryGetValue("en", out var en) && en.TryGetValue(verbId, out var fallback) ? fallback : string.Empty;
    }

    public bool HasTranslation(string verbId, string language) =>
        _translations.TryGetValue(language, out var map) && map.TryGetValue(verbId, out var text) && !string.IsNullOrWhiteSpace(text);

    public IEnumerable<string> LoadedTranslationLanguages => _translations.Keys;

    /// <summary>Sentences with gaps (sentences/*.json).</summary>
    public IReadOnlyList<Sentence> Sentences => Data.Sentences;

    /// <summary>Texts for Invullen (texts/*.json).</summary>
    public IReadOnlyList<InvullenText> Texts => Data.Texts;

    /// <summary>File of each sentence and text, for error messages.</summary>
    public IReadOnlyDictionary<string, string> SourceFiles => Data.SourceFiles;

    /// <summary>"Why?" explanations per mistake type.</summary>
    public FeedbackTexts Feedback { get; }

    /// <summary>Theory sections in Dutch, ordered.</summary>
    public IReadOnlyList<UitlegSection> Uitleg => Data.Uitleg;

    /// <summary>Reviewed translations of the theory sections.</summary>
    public IReadOnlyList<UitlegTranslation> UitlegTranslations => Data.UitlegTranslations;

    public UitlegSection? FindUitleg(string slug) =>
        Uitleg.FirstOrDefault(s => string.Equals(s.Slug, slug, StringComparison.OrdinalIgnoreCase));

    /// <summary>The translation of a section, only if it was made from the current Dutch version.</summary>
    public UitlegTranslation? FindUitlegTranslation(string slug, string language)
    {
        var section = FindUitleg(slug);
        return section is null
            ? null
            : UitlegTranslations.FirstOrDefault(t =>
                string.Equals(t.Slug, section.Slug, StringComparison.Ordinal)
                && string.Equals(t.Language, language, StringComparison.OrdinalIgnoreCase)
                && t.SourceVersion == section.Version);
    }
}
