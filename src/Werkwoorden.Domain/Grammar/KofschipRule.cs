using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Grammar;

/// <summary>
/// ’t kofschip: a weak verb whose stem ends in t, k, f, s, ch or p gets -te(n)/-t, otherwise -de(n)/-d.
/// The letter is taken from the infinitive (verhuizen → z → verhuisde; leven → v → leefde).
/// Also builds the "regular" forms of any verb, used for typical-mistake distractors (loopte, geloopt).
/// </summary>
public static class KofschipRule
{
    private static readonly string[] UnstressedPrefixes = ["be", "ge", "her", "ont", "ver", "er", "onder"];

    /// <summary>"te" or "de" for the verb's imperfectum.</summary>
    public static string PastSuffix(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return PastSuffix(MainInfinitive(verb));
    }

    public static string PastSuffix(string infinitive) => TakesTe(RawStem(infinitive)) ? "te" : "de";

    /// <summary>The imperfectum, plural and participle the verb would have if it were weak.</summary>
    public static (string Singular, string Plural, string Participle) RegularForms(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        var infinitive = MainInfinitive(verb);
        var raw = RawStem(infinitive);
        var stem = SpelledStem(raw);
        var te = TakesTe(raw);
        var singular = stem + (te ? "te" : "de");

        var participle = HasUnstressedPrefix(infinitive) ? stem : WithGe(stem);
        if (!stem.EndsWith('t') && !stem.EndsWith('d'))
        {
            participle += te ? "t" : "d";
        }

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

    /// <summary>Infinitive minus -en (or -n for gaan, zien, doen): werken → werk, verhuizen → verhuiz.</summary>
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

    /// <summary>be-, ge-, her-, ont-, ver-, er- count as a prefix only if a real stem with a vowel follows (betalen, not bellen).</summary>
    private static bool HasUnstressedPrefix(string infinitive) =>
        UnstressedPrefixes.Any(p => infinitive.StartsWith(p, StringComparison.Ordinal)
            && RawStem(infinitive[p.Length..]) is { Length: >= 2 } rest
            && rest.Any(IsVowel));

    private static bool IsVowel(char c) => "aeiouyë".Contains(c, StringComparison.Ordinal);
}
