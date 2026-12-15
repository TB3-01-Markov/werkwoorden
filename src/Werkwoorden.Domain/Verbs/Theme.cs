namespace Werkwoorden.Domain.Verbs;

/// <summary>A set of verbs for one everyday situation. Names are keyed by language code (nl, en, ru …).</summary>
public sealed record Theme
{
    public required string Id { get; init; }

    public required IReadOnlyDictionary<string, string> Names { get; init; }

    /// <summary>OpenMoji hexcode of the theme's picture (file icons/{Icon}.svg), or null.</summary>
    public string? Icon { get; init; }

    public string Name(string language) =>
        Names.TryGetValue(language, out var name) ? name
        : Names.TryGetValue("en", out var en) ? en
        : Id;
}
