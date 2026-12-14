using System.Globalization;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>
/// Which verbs a page works with: a theme, a random set with filters, or an explicit list.
/// Round-trips through the URL, e.g. <c>/kiezen?thema=beweging</c> or
/// <c>/kaarten?set=willekeurig&amp;n=20&amp;niveau=A2&amp;onregelmatig=1&amp;seed=42</c>.
/// </summary>
public sealed record VerbSetRequest
{
    public static readonly IReadOnlyList<int> RandomSizes = [10, 20];

    /// <summary>Theme and the reference filters (US-03).</summary>
    public VerbFilter Filter { get; init; } = new();

    /// <summary>"Willekeurig": a random set instead of a theme.</summary>
    public bool Random { get; init; }

    /// <summary>Size of a random set (10 or 20).</summary>
    public int Count { get; init; } = 10;

    /// <summary>Only strong and mixed verbs.</summary>
    public bool IrregularOnly { get; init; }

    /// <summary>Explicit verb ids (from a search in the reference).</summary>
    public IReadOnlyList<string> VerbIds { get; init; } = [];

    /// <summary>Seed for the random choice, so a set can be shared and repeated.</summary>
    public int? Seed { get; init; }

    public bool IsEmpty => Filter.IsEmpty && !Random && VerbIds.Count == 0 && !IrregularOnly;

    public static VerbSetRequest ForTheme(string theme) => new() { Filter = new VerbFilter { Theme = theme } };

    public VerbSetRequest WithSeed(int seed) => this with { Seed = seed };

    public string ToQueryString(bool includeSeed = true)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        if (VerbIds.Count > 0)
        {
            pairs.Add(new("ww", string.Join(",", VerbIds)));
        }
        else
        {
            if (Random)
            {
                pairs.Add(new("set", "willekeurig"));
                pairs.Add(new("n", Count.ToString(CultureInfo.InvariantCulture)));
            }

            pairs.AddRange(Filter.ToQuery());
            if (IrregularOnly)
            {
                pairs.Add(new("onregelmatig", "1"));
            }
        }

        if (includeSeed && Seed is not null)
        {
            pairs.Add(new("seed", Seed.Value.ToString(CultureInfo.InvariantCulture)));
        }

        return string.Join("&", pairs.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    public static VerbSetRequest Parse(Func<string, string?> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ids = (query("ww") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var count = int.TryParse(query("n"), out var n) && RandomSizes.Contains(n) ? n : 10;
        return new VerbSetRequest
        {
            Filter = VerbFilter.Parse(query),
            Random = string.Equals(query("set"), "willekeurig", StringComparison.OrdinalIgnoreCase),
            Count = count,
            IrregularOnly = query("onregelmatig") is "1" or "true",
            VerbIds = ids,
            Seed = int.TryParse(query("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed) ? seed : null,
        };
    }
}

/// <summary>The verbs chosen for a page.</summary>
public sealed record VerbSet(IReadOnlyList<Verb> Verbs, int Available, bool TooFew);

/// <summary>Chooses the verbs for a <see cref="VerbSetRequest"/>.</summary>
public static class VerbSetPicker
{
    /// <summary>A page never shows more verbs than this from one theme or filter.</summary>
    public const int MaxSetSize = 20;

    /// <summary>Fewer verbs than this repeat too fast: the page warns.</summary>
    public const int MinUsefulSize = 8;

    /// <summary>Verbs that match the request before the random choice (used for counts and warnings).</summary>
    public static IReadOnlyList<Verb> Candidates(IReadOnlyList<Verb> all, VerbSetRequest request)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(request);

        if (request.VerbIds.Count > 0)
        {
            var byId = all.ToDictionary(v => v.Id, StringComparer.OrdinalIgnoreCase);
            return request.VerbIds.Select(id => byId.GetValueOrDefault(id)).OfType<Verb>().Distinct().ToList();
        }

        return all.Where(v => request.Filter.Matches(v) && (!request.IrregularOnly || v.IsIrregular)).ToList();
    }

    public static VerbSet Pick(IReadOnlyList<Verb> all, VerbSetRequest request, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var candidates = Candidates(all, request);
        var size = request.Random ? request.Count : MaxSetSize;
        var chosen = candidates.Count > size || request.Random
            ? Shuffle(candidates, random).Take(size).ToList()
            : candidates.ToList();
        return new VerbSet(chosen, candidates.Count, candidates.Count < MinUsefulSize);
    }

    public static VerbSet Pick(IReadOnlyList<Verb> all, VerbSetRequest request) =>
        Pick(all, request, request.Seed is int seed ? new Random(seed) : new Random());

    /// <summary>Fisher–Yates shuffle into a new list.</summary>
    public static List<T> Shuffle<T>(IEnumerable<T> items, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
