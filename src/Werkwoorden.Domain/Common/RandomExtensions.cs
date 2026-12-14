namespace Werkwoorden.Domain.Common;

public static class RandomExtensions
{
    /// <summary>A shuffled copy (Fisher–Yates); the same seed gives the same order.</summary>
    public static List<T> Shuffled<T>(this IEnumerable<T> items, Random random)
    {
        ArgumentNullException.ThrowIfNull(items);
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
