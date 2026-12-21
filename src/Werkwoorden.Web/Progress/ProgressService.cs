using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Scoring;

namespace Werkwoorden.Web.Progress;

/// <summary>One checked answer for <see cref="ProgressService"/>.</summary>
public sealed record Answer(string VerbId, string? ItemId, bool Correct, int BasePoints);

/// <summary>
/// The current visitor's progress for one circuit. Pages and the header share it;
/// <see cref="Changed"/> tells them to re-render. Loaded lazily after the first render
/// (localStorage is not available during prerender).
/// </summary>
public sealed class ProgressService(IProgressStore store, TimeProvider clock) : IDisposable
{
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private ProgressSnapshot? _snapshot;
    private Task? _loading;

    // What this tab last read or wrote: the revision and the points at that moment, and what changed since.
    private readonly ProgressChanges _changes = new();
    private int _savedRevision;
    private int _savedPoints;

    public event Action? Changed;

    public bool IsLoaded => _snapshot is not null;

    /// <summary>
    /// False when stored progress exists but could not be read. Then nothing is saved, so the
    /// learner's real progress is not overwritten by an empty one; pages show a notice instead.
    /// </summary>
    public bool IsAvailable { get; private set; } = true;

    public ProgressSnapshot Snapshot => _snapshot ?? new ProgressSnapshot();

    /// <summary>
    /// Loads progress once per circuit. The page and the header badge may both ask at the same time;
    /// they share one load, so a second load can never overwrite answers saved in between.
    /// </summary>
    public Task EnsureLoadedAsync() => _loading ??= LoadAsync();

    private async Task LoadAsync()
    {
        var load = await store.LoadAsync();
        IsAvailable = load.Status != LoadStatus.Failed;
        _snapshot = load.Snapshot;
        RememberSaved();
        Changed?.Invoke();
    }

    /// <summary>Kaarten: "Didn't know" puts the verb on the mistake list; Kaarten give no points.</summary>
    public async Task RecordSelfCheckAsync(string verbId, bool knew)
    {
        await EnsureLoadedAsync();
        var now = Now();
        if (!knew)
        {
            _snapshot!.AddMistake(verbId, Modes.Kaarten, null, now);
            _changes.Mistake(verbId, Modes.Kaarten, null);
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
        var now = Now();
        var result = Apply(new Answer(verbId, itemId, correct, basePoints), mode, now);
        await SaveAsync(now);
        return result;
    }

    /// <summary>
    /// Several answers at once (Invullen): each field counts for the streak, wrong fields go on the
    /// mistake list, and <paramref name="extraPoints"/> (the perfect-text bonus) is added. Saved once.
    /// Returns the points earned including streak bonuses.
    /// </summary>
    public async Task<int> RecordAnswersAsync(string mode, IEnumerable<Answer> answers, int extraPoints)
    {
        ArgumentNullException.ThrowIfNull(answers);
        await EnsureLoadedAsync();
        var now = Now();
        var total = answers.Sum(answer => Apply(answer, mode, now).Points) + extraPoints;
        _snapshot!.Points += extraPoints;
        await SaveAsync(now);
        return total;
    }

    public bool IsMastered(string verbId) => Snapshot.Verbs.TryGetValue(verbId, out var stat) && stat.Mastered;

    /// <summary>
    /// Deletes all progress in this browser (after the learner confirmed). An empty snapshot is written with a
    /// higher revision instead of removing the key: the revision must never go back, or another tab that read
    /// an old revision could take a later one for its own and overwrite the reset (second review, N-01).
    /// </summary>
    public async Task ResetAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            var stored = await store.LoadAsync();
            _snapshot = new ProgressSnapshot
            {
                Revision = Math.Max(_snapshot?.Revision ?? 0, stored.Snapshot.Revision) + 1,
                UpdatedAt = Now(),
            };
            await store.SaveAsync(_snapshot);   // if this fails, the next save still writes the empty snapshot
            _loading = Task.CompletedTask;
            IsAvailable = true;
            RememberSaved();
        }
        finally
        {
            _saveLock.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>Whole seconds are enough and keep the stored JSON shorter.</summary>
    private DateTimeOffset Now()
    {
        var now = clock.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
    }

    /// <summary>One answer: points and streak, mistake list, verb statistics and mastery.</summary>
    private (int Points, bool Bonus) Apply(Answer answer, string mode, DateTimeOffset now)
    {
        var snapshot = _snapshot!;
        var (points, streak, bonus) = ScoreRules.Answer(snapshot.AnswerStreak, answer.Correct, answer.BasePoints);
        snapshot.Points += points;
        snapshot.AnswerStreak = streak;
        if (!answer.Correct)
        {
            snapshot.AddMistake(answer.VerbId, mode, answer.ItemId, now);
            _changes.Mistake(answer.VerbId, mode, answer.ItemId);
        }

        if (!snapshot.Verbs.TryGetValue(answer.VerbId, out var stat))
        {
            stat = snapshot.Verbs[answer.VerbId] = new VerbStat();
        }

        stat.LastSeen = now;
        _changes.Verb(answer.VerbId);
        MasteryRules.Apply(stat, mode, answer.Correct);
        return (points, bonus);
    }

    private async Task SaveAsync(DateTimeOffset now)
    {
        if (!IsAvailable)
        {
            Changed?.Invoke();
            return;
        }

        await _saveLock.WaitAsync();
        try
        {
            var snapshot = _snapshot!;

            // Another tab may have saved since this one last read or wrote: build on its progress.
            var stored = await store.LoadAsync();
            if (stored.Status != LoadStatus.Failed && stored.Snapshot.Revision != _savedRevision)
            {
                ProgressMerge.Into(snapshot, stored.Snapshot, _changes, snapshot.Points - _savedPoints);
            }

            snapshot.Revision = Math.Max(snapshot.Revision, stored.Snapshot.Revision) + 1;
            snapshot.UpdatedAt = now;
            if (await store.SaveAsync(snapshot))
            {
                RememberSaved();
            }

            // Not written (storage full, a hiccup): keep what changed since the last real save, so the next
            // save still adds it on top of the stored progress instead of losing it.
        }
        finally
        {
            _saveLock.Release();
        }

        Changed?.Invoke();
    }

    public void Dispose() => _saveLock.Dispose();

    private void RememberSaved()
    {
        _savedRevision = _snapshot!.Revision;
        _savedPoints = _snapshot.Points;
        _changes.Clear();
    }
}
