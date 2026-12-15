namespace Werkwoorden.Domain.Verbs;

/// <summary>
/// Kind of verb for the reference filter (<c>type=</c>): <see cref="Irregular"/> means strong verbs only;
/// mixed verbs have their own kind. (The random set's "irregular only" option is wider: strong and mixed,
/// see <see cref="Verb.IsIrregular"/>.)
/// </summary>
public enum VerbKind
{
    Regular,
    Irregular,
    Mixed,
}

/// <summary>
/// Reference filters. All filters combine (AND). They round-trip through the URL query string
/// with Dutch keys, so a filtered list or an exercise can be shared as a link:
/// <c>?thema=beweging&amp;type=onregelmatig&amp;hulp=zijn&amp;scheidbaar=1&amp;niveau=A2&amp;top=100</c>.
/// </summary>
public sealed record VerbFilter
{
    public static readonly IReadOnlyList<int> TopOptions = [50, 100, 200];

    public string? Theme { get; init; }

    public VerbKind? Kind { get; init; }

    public Auxiliary? Auxiliary { get; init; }

    public bool SeparableOnly { get; init; }

    /// <summary>Maximum level: A2 means A1 and A2.</summary>
    public Level? Level { get; init; }

    /// <summary>Only the N most frequent verbs.</summary>
    public int? Top { get; init; }

    public bool IsEmpty =>
        Theme is null && Kind is null && Auxiliary is null && !SeparableOnly && Level is null && Top is null;

    public bool Matches(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return (Theme is null || verb.Themes.Contains(Theme, StringComparer.OrdinalIgnoreCase))
            && (Kind is null || KindOf(verb) == Kind)
            && (Auxiliary is null || verb.Auxiliaries.Contains(Auxiliary.Value))
            && (!SeparableOnly || verb.IsSeparable)
            && (Level is null || verb.Level <= Level)
            && (Top is null || verb.FrequencyRank <= Top);
    }

    public IReadOnlyList<Verb> Apply(IEnumerable<Verb> verbs) => verbs.Where(Matches).ToList();

    public static VerbKind KindOf(Verb verb) => verb.Type switch
    {
        VerbType.Weak => VerbKind.Regular,
        VerbType.Mixed => VerbKind.Mixed,
        _ => VerbKind.Irregular,
    };

    /// <summary>Query-string pairs, in a stable order, without empty values.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> ToQuery()
    {
        var pairs = new List<KeyValuePair<string, string>>();
        if (Theme is not null)
        {
            pairs.Add(new("thema", Theme));
        }

        if (Kind is not null)
        {
            pairs.Add(new("type", Kind switch
            {
                VerbKind.Regular => "regelmatig",
                VerbKind.Mixed => "gemengd",
                _ => "onregelmatig",
            }));
        }

        if (Auxiliary is not null)
        {
            pairs.Add(new("hulp", Auxiliary == Verbs.Auxiliary.Zijn ? "zijn" : "hebben"));
        }

        if (SeparableOnly)
        {
            pairs.Add(new("scheidbaar", "1"));
        }

        if (Level is not null)
        {
            pairs.Add(new("niveau", Level.Value.ToString()));
        }

        if (Top is not null)
        {
            pairs.Add(new("top", Top.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        return pairs;
    }

    public string ToQueryString() =>
        string.Join("&", ToQuery().Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));

    /// <summary>Reads a filter from query values; unknown or invalid values are ignored.</summary>
    public static VerbFilter Parse(Func<string, string?> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new VerbFilter
        {
            Theme = NullIfEmpty(query("thema")),
            Kind = ParseKind(query("type")),
            Auxiliary = ParseAuxiliary(query("hulp")),
            SeparableOnly = query("scheidbaar") is "1" or "true",
            Level = ParseLevel(query("niveau")),
            Top = ParseTop(query("top")),
        };
    }

    /// <summary>regelmatig / onregelmatig / gemengd; anything else = no filter.</summary>
    public static VerbKind? ParseKind(string? value) => value?.ToLowerInvariant() switch
    {
        "regelmatig" => VerbKind.Regular,
        "onregelmatig" => VerbKind.Irregular,
        "gemengd" => VerbKind.Mixed,
        _ => null,
    };

    public static Auxiliary? ParseAuxiliary(string? value) => value?.ToLowerInvariant() switch
    {
        "hebben" => Verbs.Auxiliary.Hebben,
        "zijn" => Verbs.Auxiliary.Zijn,
        _ => null,
    };

    public static Level? ParseLevel(string? value) =>
        // Names only (A1, A2, B1), like content: Enum.TryParse would also take "1" or "A1,B1".
        !string.IsNullOrEmpty(value) && char.IsLetter(value[0]) && value.All(char.IsLetterOrDigit)
            && Enum.TryParse<Level>(value, ignoreCase: true, out var level) && Enum.IsDefined(level) ? level : null;

    /// <summary>Only 50, 100 or 200.</summary>
    public static int? ParseTop(string? value) =>
        int.TryParse(value, out var n) && TopOptions.Contains(n) ? n : null;

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
