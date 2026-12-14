using Werkwoorden.Domain.Text;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>
/// "Form → verbs" index over every form and every translation, built once at startup.
/// Case and diacritics are ignored, so "liep", "LIEP", "идти" and "geeindigd" all find their verb.
/// </summary>
public sealed class VerbSearchIndex
{
    private readonly List<(string Key, Verb Verb, int Weight)> _entries = [];

    public VerbSearchIndex(IEnumerable<Verb> verbs, Func<Verb, IEnumerable<string>> translations)
    {
        ArgumentNullException.ThrowIfNull(verbs);
        ArgumentNullException.ThrowIfNull(translations);

        foreach (var verb in verbs)
        {
            foreach (var form in DutchForms(verb))
            {
                Add(form, verb, weight: 0);
            }

            foreach (var translation in translations(verb))
            {
                Add(translation, verb, weight: 2);
                foreach (var word in Words(translation))
                {
                    Add(word, verb, weight: 2);
                }
            }
        }
    }

    /// <summary>
    /// Verbs matching <paramref name="query"/>: exact form matches first, then forms starting with the query,
    /// then translations; inside each group by frequency.
    /// </summary>
    public IReadOnlyList<Verb> Search(string? query)
    {
        var key = TextNormalizer.Fold(query);
        if (key.Length == 0)
        {
            return [];
        }

        var best = new Dictionary<string, (Verb Verb, int Score)>(StringComparer.Ordinal);
        foreach (var (entryKey, verb, weight) in _entries)
        {
            int score;
            if (entryKey == key)
            {
                score = weight;
            }
            else if (entryKey.StartsWith(key, StringComparison.Ordinal))
            {
                score = weight + 1;
            }
            else
            {
                continue;
            }

            if (!best.TryGetValue(verb.Id, out var current) || score < current.Score)
            {
                best[verb.Id] = (verb, score);
            }
        }

        return best.Values
            .OrderBy(x => x.Score)
            .ThenBy(x => x.Verb.FrequencyRank)
            .Select(x => x.Verb)
            .ToList();
    }

    private static IEnumerable<string> DutchForms(Verb verb)
    {
        yield return verb.Id;
        yield return verb.ImperfectSingular;
        yield return verb.ImperfectPlural;
        yield return verb.Participle;
        if (verb.IsSeparable)
        {
            yield return $"{verb.ImperfectSingular} {verb.SeparablePrefix}";
            yield return $"{verb.ImperfectPlural} {verb.SeparablePrefix}";
        }
    }

    private static IEnumerable<string> Words(string text) =>
        text.Split([' ', ',', ';', '(', ')', '/', '.'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => w.Length > 1);

    private void Add(string text, Verb verb, int weight)
    {
        var key = TextNormalizer.Fold(text);
        if (key.Length > 0)
        {
            _entries.Add((key, verb, weight));
        }
    }
}
