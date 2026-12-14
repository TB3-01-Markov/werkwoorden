using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Grammar;

/// <summary>
/// ’t kofschip: a weak verb whose stem ends in t, k, f, s, ch or p gets -te(n)/-t, otherwise -de(n)/-d.
/// The letter is taken from the infinitive (verhuizen → z → verhuisde; leven → v → leefde).
/// Also builds the "regular" forms of any verb, used for typical-mistake distractors (loopte, geloopt).
/// </summary>
public static class KofschipRule
{
    /// <summary>Unstressed, inseparable prefixes a verb may have (<see cref="Verb.InseparablePrefix"/>).</summary>
    public static readonly IReadOnlyList<string> UnstressedPrefixes = ["be", "ge", "her", "ont", "ver", "er", "onder"];

    /// <summary>
    /// Stems the spelling rules cannot derive: one-syllable verbs on -n (ik doe, ik ga) and komen (ik kom,
    /// a short o in an open syllable). Keys are infinitives without any prefix.
    /// </summary>
    private static readonly Dictionary<string, string> IrregularStems = new(StringComparer.Ordinal)
    {
        ["doen"] = "doe",
        ["zien"] = "zie",
        ["gaan"] = "ga",
        ["staan"] = "sta",
        ["slaan"] = "sla",
        ["komen"] = "kom",
    };

    /// <summary>"te" or "de" for the verb's imperfectum.</summary>
    public static string PastSuffix(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return PastSuffix(MainInfinitive(verb));
    }

    public static string PastSuffix(string infinitive) => TakesTe(RawStem(infinitive)) ? "te" : "de";

    /// <summary>
    /// The imperfectum, plural and participle the verb would have if it were weak: the typical mistake
    /// for a strong verb (loopte, geloopt; gade, gegaad; vergeette, vergeet). The stem is taken from the
    /// infinitive without separable and inseparable prefixes; an inseparable prefix replaces ge-.
    /// </summary>
    public static (string Singular, string Plural, string Participle) RegularForms(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        var main = MainInfinitive(verb);
        var prefix = verb.InseparablePrefix is { } p && main.StartsWith(p, StringComparison.Ordinal) ? p : string.Empty;
        var baseInfinitive = main[prefix.Length..];

        string raw, stem;
        if (IrregularStems.TryGetValue(baseInfinitive, out var known))
        {
            raw = stem = known;
        }
        else
        {
            raw = RawStem(baseInfinitive);
            stem = SpelledStem(raw);
        }

        var te = TakesTe(raw);
        var singular = prefix + stem + (te ? "te" : "de");

        // A single a/o/u at the end is open; before -t/-d the syllable closes and the vowel is written twice (ga → gaad).
        var participleStem = stem.Length >= 2 && "aou".Contains(stem[^1], StringComparison.Ordinal) && !IsVowel(stem[^2])
            ? stem + stem[^1]
            : stem;
        if (!stem.EndsWith('t') && !stem.EndsWith('d'))
        {
            participleStem += te ? "t" : "d";
        }

        var participle = prefix.Length > 0 ? prefix + participleStem : WithGe(participleStem);
        return (singular, singular + "n", (verb.SeparablePrefix ?? string.Empty) + participle);
    }

    /// <summary>The infinitive without a separable prefix (opbellen → bellen).</summary>
    public static string MainInfinitive(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return verb.IsSeparable && verb.Id.StartsWith(verb.SeparablePrefix!, StringComparison.Ordinal)
            ? verb.Id[verb.SeparablePrefix!.Length..]
            : verb.Id;
    }

    /// <summary>
    /// Infinitive minus -en: werken → werk, verhuizen → verhuiz. Enough to choose -te or -de;
    /// one-syllable verbs (gaan, doen) get their stem from a table in <see cref="RegularForms"/>.
    /// </summary>
    public static string RawStem(string infinitive)
    {
        ArgumentNullException.ThrowIfNull(infinitive);
        return infinitive.EndsWith("en", StringComparison.Ordinal) && infinitive.Length > 3 ? infinitive[..^2]
            : infinitive.EndsWith('n') ? infinitive[..^1]
            : infinitive;
    }

    public static bool TakesTe(string rawStem)
    {
        ArgumentNullException.ThrowIfNull(rawStem);
        return rawStem.EndsWith("ch", StringComparison.Ordinal)
            || (rawStem.Length > 0 && "tkfspx".Contains(rawStem[^1], StringComparison.Ordinal));
    }

    /// <summary>
    /// The stem as written in "ik …": lop → loop, zett → zet, verhuiz → verhuis, lev → leef.
    /// An e after an earlier vowel is a schwa and is not doubled (wandel, adem, luister).
    /// </summary>
    public static string SpelledStem(string rawStem)
    {
        ArgumentNullException.ThrowIfNull(rawStem);
        var stem = rawStem;
        if (stem.Length >= 2 && stem[^1] == stem[^2] && !IsVowel(stem[^1]))
        {
            stem = stem[..^1];
        }
        else if (stem.Length >= 2 && !IsVowel(stem[^1]) && "aeou".Contains(stem[^2], StringComparison.Ordinal)
                 && (stem.Length == 2 || !IsVowel(stem[^3]))
                 && !(stem[^2] == 'e' && stem[..^2].Any(IsVowel)))
        {
            stem = stem[..^1] + stem[^2] + stem[^1];
        }

        if (stem.EndsWith('z'))
        {
            stem = stem[..^1] + "s";
        }
        else if (stem.EndsWith('v'))
        {
            stem = stem[..^1] + "f";
        }

        return stem;
    }

    /// <summary>ge + stem; a trema keeps the vowels apart: ge + eindig → geëindig.</summary>
    private static string WithGe(string stem) =>
        stem.Length > 0 && stem[0] == 'e' ? "geë" + stem[1..]
        : stem.Length > 0 && stem[0] == 'i' ? "geï" + stem[1..]
        : "ge" + stem;

    private static bool IsVowel(char c) => "aeiouyë".Contains(c, StringComparison.Ordinal);
}
