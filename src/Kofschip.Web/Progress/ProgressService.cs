using Kofschip.Domain.Progress;
using Kofschip.Domain.Scoring;

namespace Kofschip.Web.Progress;

/// <summary>
/// The current visitor's progress for one circuit. Pages and the header share it;
/// <see cref="Changed"/> tells them to re-render. Loaded lazily after the first render
/// (localStorage is not available during prerender).
/// </summary>
public sealed class ProgressService(IProgressStore store, TimeProvider clock)
{
    private ProgressSnapshot? _snapshot;

    public event Action? Changed;

    public bool IsLoaded => _snapshot is not null;

    public ProgressSnapshot Snapshot => _snapshot ?? new ProgressSnapshot();

    public async Task EnsureLoadedAsync()
    {
        if (_snapshot is null)
        {
            _snapshot = await store.LoadAsync();
            Changed?.Invoke();
        }
    }

    /// <summary>Kaarten: "Didn't know" puts the verb on the mistake list; Kaarten give no points.</summary>
    public async Task RecordSelfCheckAsync(string verbId, bool knew)
    {
        await EnsureLoadedAsync();
        var now = clock.GetUtcNow();
        if (!knew)
        {
            _snapshot!.AddMistake(verbId, Modes.Kaarten, null, now);
        }

        await SaveAsync(now);
    }

    /// <summary>
    /// A checked answer in an exercise: adds points (with the streak bonus), and a wrong answer
    /// goes on the mistake list. Returns the points earned, including any bonus.
    /// </summary>
    public async Task<(int Points, bool Bonus)> RecordAnswerAsync(string verbId, string mode, string? itemId, bool correct, int basePoints)
    {
        await EnsureLoadedAsync();
        var now = clock.GetUtcNow();
        var snapshot = _snapshot!;
        var (points, streak, bonus) = ScoreRules.Answer(snapshot.AnswerStreak, correct, basePoints);
        snapshot.Points += points;
        snapshot.AnswerStreak = streak;
        if (!correct)
        {
            snapshot.AddMistake(verbId, mode, itemId, now);
        }

        var stat = snapshot.Verbs.TryGetValue(verbId, out var existing) ? existing : snapshot.Verbs[verbId] = new VerbStat();
        stat.LastSeen = now;

        await SaveAsync(now);
        return (points, bonus);
    }

    private async Task SaveAsync(DateTimeOffset now)
    {
        _snapshot!.UpdatedAt = now;
        await store.SaveAsync(_snapshot);
        Changed?.Invoke();
    }
}
