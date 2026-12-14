namespace Werkwoorden.Domain.Progress;

/// <summary>
/// Combines this tab's unsaved changes with progress another tab saved in the meantime,
/// so two open tabs never overwrite each other's answers.
/// </summary>
public static class ProgressMerge
{
    /// <summary>
    /// Rebuilds <paramref name="local"/> on top of <paramref name="stored"/>:
    /// points = stored points + what this tab earned since its last save;
    /// verbs and mistakes this tab touched since <paramref name="since"/> win over older stored ones;
    /// everything else comes from <paramref name="stored"/>. The answer streak stays this tab's own.
    /// </summary>
    public static void Into(ProgressSnapshot local, ProgressSnapshot stored, DateTimeOffset since, int pointsEarned)
    {
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(stored);

        var verbs = new Dictionary<string, VerbStat>(stored.Verbs, StringComparer.Ordinal);
        foreach (var (id, stat) in local.Verbs)
        {
            var touchedHere = stat.LastSeen >= since;
            if (touchedHere && (!verbs.TryGetValue(id, out var other) || stat.LastSeen >= other.LastSeen))
            {
                verbs[id] = stat;
            }
        }

        var mistakes = new List<MistakeEntry>(stored.Mistakes);
        foreach (var mistake in local.Mistakes.Where(m => m.CreatedAt >= since))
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
