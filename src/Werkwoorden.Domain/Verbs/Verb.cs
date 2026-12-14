namespace Werkwoorden.Domain.Verbs;

/// <summary>Auxiliary verb used to build perfectum and plusquamperfectum.</summary>
public enum Auxiliary
{
    Hebben,
    Zijn,
}

/// <summary>Weak verbs follow the ’t kofschip rule; strong and mixed verbs must be learned.</summary>
public enum VerbType
{
    Weak,
    Strong,
    Mixed,
}

public enum Level
{
    A1,
    A2,
    B1,
}

/// <summary>
/// One entry of the verb reference. Perfectum and plusquamperfectum are not stored:
/// they are built from <see cref="Auxiliaries"/> and <see cref="Participle"/> by the FormBuilder.
/// </summary>
public sealed record Verb
{
    /// <summary>The infinitive; also the key used in URLs and content files.</summary>
    public required string Id { get; init; }

    /// <summary>Imperfectum singular without a separable prefix (opbellen → belde).</summary>
    public required string ImperfectSingular { get; init; }

    /// <summary>Imperfectum plural without a separable prefix (opbellen → belden).</summary>
    public required string ImperfectPlural { get; init; }

    /// <summary>Voltooid deelwoord, including a separable prefix (opbellen → opgebeld).</summary>
    public required string Participle { get; init; }

    public required IReadOnlyList<Auxiliary> Auxiliaries { get; init; }

    public required VerbType Type { get; init; }

    public string? SeparablePrefix { get; init; }

    /// <summary>
    /// Unstressed, inseparable prefix (be-, ge-, her-, ont-, ver-, er-, onder-): such verbs get no ge- in the
    /// participle (betalen → betaald). Stored, not guessed: "geven" starts with ge- but has no prefix.
    /// </summary>
    public string? InseparablePrefix { get; init; }

    public bool Reflexive { get; init; }

    public required int FrequencyRank { get; init; }

    public required Level Level { get; init; }

    public IReadOnlyList<string> Themes { get; init; } = [];

    /// <summary>OpenMoji code (file name without .svg), or null when no fitting icon exists.</summary>
    public string? Icon { get; init; }

    /// <summary>Example sentence in imperfectum.</summary>
    public required string Example { get; init; }

    public string Infinitive => Id;

    /// <summary>Strong and mixed verbs are irregular: their forms do not follow ’t kofschip alone.</summary>
    public bool IsIrregular => Type != VerbType.Weak;

    public bool IsSeparable => !string.IsNullOrEmpty(SeparablePrefix);

    public bool UsesHebben => Auxiliaries.Contains(Auxiliary.Hebben);

    public bool UsesZijn => Auxiliaries.Contains(Auxiliary.Zijn);

    /// <summary>The infinitive as shown to a learner: "zich vergissen" for reflexive verbs.</summary>
    public string DisplayInfinitive => Reflexive ? $"zich {Id}" : Id;
}
