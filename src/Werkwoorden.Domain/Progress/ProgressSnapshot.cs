namespace Werkwoorden.Domain.Progress;

/// <summary>Exercise modes, as stored in progress and mistake entries.</summary>
public static class Modes
{
    public const string Kaarten = "kaarten";
    public const string Kiezen = "kiezen";
    public const string Invullen = "invullen";
}

/// <summary>Per-verb statistics used for "mastered".</summary>
public sealed class VerbStat
{
    public int CorrectStreak { get; set; }

    /// <summary>Modes that contributed to the current streak.</summary>
    public List<string> ModesInStreak { get; set; } = [];

    public bool Mastered { get; set; }

    public DateTimeOffset LastSeen { get; set; }
}

/// <summary>A verb the learner got wrong; Herhalen (v2) will show it again.</summary>
public sealed class MistakeEntry
{
    // Not "required": a stored entry without them must not make the whole progress unreadable;
    // the store drops such entries when it normalizes (second review, N-02).
    public string VerbId { get; init; } = string.Empty;

    public string Mode { get; init; } = string.Empty;

    /// <summary>The exercise item (sentence or text id), or null for a card.</summary>
    public string? ItemId { get; init; }

    public DateTimeOffset CreatedAt { get; set; }

    public int CorrectInRow { get; set; }
}

/// <summary>
/// The learner's progress. The same object for a guest (browser) and, in v2, for an account (server):
/// only the store changes.
/// </summary>
public sealed class ProgressSnapshot
{
    public const int CurrentVersion = 1;

    /// <summary>The mistake list keeps the most recent entries only, so stored progress stays small.</summary>
    public const int MaxMistakes = 300;

    public int Version { get; set; } = CurrentVersion;

    public int Points { get; set; }

    /// <summary>Correct answers in a row across exercises (bonus every 5).</summary>
    public int AnswerStreak { get; set; }

    public Dictionary<string, VerbStat> Verbs { get; set; } = new(StringComparer.Ordinal);

    public List<MistakeEntry> Mistakes { get; set; } = [];

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Goes up by one on every save. A tab sees from it that another tab saved in between.</summary>
    public int Revision { get; set; }

    /// <summary>Adds a mistake; the same verb, mode and item is stored once (its "correct in a row" restarts).</summary>
    public void AddMistake(string verbId, string mode, string? itemId, DateTimeOffset now)
    {
        var existing = Mistakes.FirstOrDefault(m => m.VerbId == verbId && m.Mode == mode && m.ItemId == itemId);
        if (existing is not null)
        {
            existing.CorrectInRow = 0;
            existing.CreatedAt = now;
            return;
        }

        Mistakes.Add(new MistakeEntry { VerbId = verbId, Mode = mode, ItemId = itemId, CreatedAt = now });
        if (Mistakes.Count > MaxMistakes)
        {
            Mistakes.RemoveRange(0, Mistakes.Count - MaxMistakes);
        }
    }
}

public enum LoadStatus
{
    Loaded,

    /// <summary>Nothing stored yet (a new learner).</summary>
    Empty,

    /// <summary>Stored progress exists but could not be read. It must not be overwritten.</summary>
    Failed,
}

public sealed record ProgressLoad(LoadStatus Status, ProgressSnapshot Snapshot)
{
    public static ProgressLoad Empty() => new(LoadStatus.Empty, new ProgressSnapshot());

    public static ProgressLoad Failed() => new(LoadStatus.Failed, new ProgressSnapshot());
}

/// <summary>Where progress is kept: the browser for guests, the server for accounts (v2).</summary>
public interface IProgressStore
{
    Task<ProgressLoad> LoadAsync();

    /// <summary>Saves the snapshot; false when it could not be written (nothing was changed then).</summary>
    Task<bool> SaveAsync(ProgressSnapshot snapshot);
}
