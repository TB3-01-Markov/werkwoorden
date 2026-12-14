using Kofschip.Domain.Verbs;

namespace Kofschip.Content;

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

    internal ContentStore(
        string dataDirectory,
        IReadOnlyList<Verb> verbs,
        IReadOnlyList<Theme> themes,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> translations)
    {
        DataDirectory = dataDirectory;
        Verbs = verbs;
        Themes = themes;
        _translations = translations;
        _verbsById = verbs.ToDictionary(v => v.Id, StringComparer.OrdinalIgnoreCase);
        _themesById = themes.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        SearchIndex = new VerbSearchIndex(verbs, v => _translations.Values
            .Select(map => map.GetValueOrDefault(v.Id))
            .OfType<string>());
    }

    public string DataDirectory { get; }

    /// <summary>All verbs, ordered by frequency rank.</summary>
    public IReadOnlyList<Verb> Verbs { get; }

    public IReadOnlyList<Theme> Themes { get; }

    /// <summary>Search over all forms and all translations.</summary>
    public VerbSearchIndex SearchIndex { get; }

    public static string DefaultDataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    /// <summary>Reads all content files from <paramref name="dataDirectory"/>.</summary>
    public static ContentStore Load(string? dataDirectory = null) =>
        ContentLoader.Load(dataDirectory ?? DefaultDataDirectory);

    public Verb? FindVerb(string id) => _verbsById.GetValueOrDefault(id.Trim());

    public Theme? FindTheme(string id) => _themesById.GetValueOrDefault(id.Trim());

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
}
