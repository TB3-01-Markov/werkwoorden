namespace Werkwoorden.Domain.Progress;

/// <summary>What one tab changed since it last read or wrote the stored progress.</summary>
public sealed class ProgressChanges
{
    private readonly HashSet<string> _verbs = new(StringComparer.Ordinal);
    private readonly HashSet<(string VerbId, string Mode, string? ItemId)> _mistakes = [];

    public IReadOnlySet<string> Verbs => _verbs;

    public void Verb(string verbId) => _verbs.Add(verbId);

    public void Mistake(string verbId, string mode, string? itemId) => _mistakes.Add((verbId, mode, itemId));

    public bool Touched(MistakeEntry mistake)
    {
        ArgumentNullException.ThrowIfNull(mistake);
        return _mistakes.Contains((mistake.VerbId, mistake.Mode, mistake.ItemId));
    }

    public void Clear()
    {
        _verbs.Clear();
        _mistakes.Clear();
    }
}

/// <summary>
/// Combines this tab's unsaved changes with progress another tab saved in the meantime,
/// so two open tabs never overwrite each other's answers.
/// </summary>
public static class ProgressMerge
{
    /// <summary>
    /// Rebuilds <paramref name="local"/> on top of <paramref name="stored"/>:
    /// points = stored points + what this tab earned since its last save;
    /// verbs and mistakes this tab changed since then (<paramref name="changes"/>) replace the stored ones;
    /// everything else comes from <paramref name="stored"/>. The answer streak stays this tab's own.
    /// Changes are tracked explicitly, not by time: timestamps have whole seconds, and an old verb
    /// seen in the same second as the last save must not come back after a reset in another tab.
    /// </summary>
    public static void Into(ProgressSnapshot local, ProgressSnapshot stored, ProgressChanges changes, int pointsEarned)
    {
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(changes);

        var verbs = new Dictionary<string, VerbStat>(stored.Verbs, StringComparer.Ordinal);
        foreach (var id in changes.Verbs)
        {
            if (local.Verbs.TryGetValue(id, out var stat))
            {
                verbs[id] = stat;
            }
        }

        var mistakes = new List<MistakeEntry>(stored.Mistakes);
        foreach (var mistake in local.Mistakes.Where(changes.Touched))
        {
            mistakes.RemoveAll(m => SameItem(m, mistake));
            mistakes.Add(mistake);
        }

        local.Points = Math.Max(0, stored.Points + pointsEarned);
        local.Verbs = verbs;
        local.Mistakes = mistakes
            .OrderBy(m => m.CreatedAt)
            .TakeLast(ProgressSnapshot.MaxMistakes)
            .ToList();
    }

    private static bool SameItem(MistakeEntry a, MistakeEntry b) =>
        a.VerbId == b.VerbId && a.Mode == b.Mode && a.ItemId == b.ItemId;
}
