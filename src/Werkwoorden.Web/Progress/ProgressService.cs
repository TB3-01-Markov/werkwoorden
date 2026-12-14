using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Scoring;

namespace Werkwoorden.Web.Progress;

/// <summary>
/// The current visitor's progress for one circuit. Pages and the header share it;
/// <see cref="Changed"/> tells them to re-render. Loaded lazily after the first render
/// (localStorage is not available during prerender).
/// </summary>
public sealed class ProgressService(IProgressStore store, TimeProvider clock)
{
    private ProgressSnapshot? _snapshot;
    private Task? _loading;

    public event Action? Changed;

    public bool IsLoaded => _snapshot is not null;

    public ProgressSnapshot Snapshot => _snapshot ?? new ProgressSnapshot();

    /// <summary>
    /// Loads progress once per circuit. The page and the header badge may both ask at the same time;
    /// they share one load, so a second load can never overwrite answers saved in between.
    /// </summary>
    public Task EnsureLoadedAsync() => _loading ??= LoadAsync();

    private async Task LoadAsync()
    {
        _snapshot = await store.LoadAsync();
        Changed?.Invoke();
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
        MasteryRules.Apply(stat, mode, correct);

        await SaveAsync(now);
        return (points, bonus);
    }

    /// <summary>
    /// Several answers at once (Invullen): each field counts for the streak, wrong fields go on the
    /// mistake list, and <paramref name="extraPoints"/> (the perfect-text bonus) is added. Saved once.
    /// Returns the points earned including streak bonuses.
    /// </summary>
    public async Task<int> RecordAnswersAsync(string mode, IEnumerable<(string VerbId, string ItemId, bool Correct, int Points)> answers, int extraPoints)
    {
        ArgumentNullException.ThrowIfNull(answers);
        await EnsureLoadedAsync();
        var now = clock.GetUtcNow();
        var snapshot = _snapshot!;
        var total = extraPoints;
        foreach (var (verbId, itemId, correct, basePoints) in answers)
        {
            var (points, streak, _) = ScoreRules.Answer(snapshot.AnswerStreak, correct, basePoints);
            total += points;
            snapshot.AnswerStreak = streak;
            if (!correct)
            {
                snapshot.AddMistake(verbId, mode, itemId, now);
            }

            var stat = snapshot.Verbs.TryGetValue(verbId, out var existing) ? existing : snapshot.Verbs[verbId] = new VerbStat();
            stat.LastSeen = now;
            MasteryRules.Apply(stat, mode, correct);
        }

        snapshot.Points += total;
        await SaveAsync(now);
        return total;
    }

    public bool IsMastered(string verbId) => Snapshot.Verbs.TryGetValue(verbId, out var stat) && stat.Mastered;

    /// <summary>Deletes all progress in this browser (after the learner confirmed).</summary>
    public async Task ResetAsync()
    {
        await store.ClearAsync();
        _snapshot = new ProgressSnapshot();
        _loading = Task.CompletedTask;
        Changed?.Invoke();
    }

    private async Task SaveAsync(DateTimeOffset now)
    {
        _snapshot!.UpdatedAt = now;
        await store.SaveAsync(_snapshot);
        Changed?.Invoke();
    }
}
