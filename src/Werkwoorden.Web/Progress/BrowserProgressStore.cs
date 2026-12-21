using System.Text.Json;
using System.Text.Json.Serialization;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Web.Services;

namespace Werkwoorden.Web.Progress;

/// <summary>
/// Guest progress as JSON in localStorage, with a format version. The value is read as a stream,
/// so its size is not limited by SignalR. Three outcomes are kept apart: nothing stored (new learner),
/// stored and read, or stored but unreadable — the last one must never be overwritten.
/// </summary>
public sealed partial class BrowserProgressStore(BrowserStorage storage, ILogger<BrowserProgressStore> logger) : IProgressStore
{
    public const string Key = BrowserStorage.ProgressKey;

    /// <summary>Where unreadable progress is copied before a fresh start.</summary>
    public const string BackupKey = BrowserStorage.ProgressKey + ".broken";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // Leave out zeros, false and empty values: a smaller value in localStorage.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    public async Task<ProgressLoad> LoadAsync()
    {
        var read = await storage.ReadLargeAsync(Key);
        if (read.Status == StorageStatus.Failed)
        {
            return ProgressLoad.Failed();
        }

        if (read.Status == StorageStatus.Missing || string.IsNullOrWhiteSpace(read.Value))
        {
            return ProgressLoad.Empty();
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<ProgressSnapshot>(read.Value, Json);
            if (snapshot is null)
            {
                return ProgressLoad.Empty();
            }

            if (snapshot.Version > ProgressSnapshot.CurrentVersion)
            {
                // Written by a newer version of the site (e.g. before a rollback): valid data that this version
                // cannot read. Read-only mode, so it survives until the newer version is back (N-02).
                LogNewerFormat(logger, snapshot.Version);
                return ProgressLoad.Failed();
            }

            return new ProgressLoad(LoadStatus.Loaded, Normalize(snapshot));
        }
        catch (JsonException ex)
        {
            // Broken JSON cannot be repaired; a fresh start is better than a broken site (D-61).
            // A copy is kept first, so the data can still be recovered by hand.
            LogBrokenJson(logger, ex, BackupKey);
            await storage.SetAsync(BackupKey, read.Value);
            return ProgressLoad.Empty();
        }
    }

    public Task<bool> SaveAsync(ProgressSnapshot snapshot) =>
        storage.SetAsync(Key, Serialize(snapshot));

    public static string Serialize(ProgressSnapshot snapshot) => JsonSerializer.Serialize(snapshot, Json);

    /// <summary>
    /// Valid JSON can still hold nulls or nonsense (an old bug, a manual edit). Everything that could
    /// throw later is dropped or repaired here, so the pages never see it.
    /// </summary>
    public static ProgressSnapshot Normalize(ProgressSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        snapshot.Verbs = (snapshot.Verbs ?? [])
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && kv.Value is not null)
            .ToDictionary(
                kv => kv.Key,
                kv =>
                {
                    kv.Value.ModesInStreak = (kv.Value.ModesInStreak ?? []).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
                    kv.Value.CorrectStreak = Math.Max(0, kv.Value.CorrectStreak);
                    return kv.Value;
                },
                StringComparer.Ordinal);
        snapshot.Mistakes = (snapshot.Mistakes ?? [])
            .Where(m => m is not null && !string.IsNullOrWhiteSpace(m.VerbId) && !string.IsNullOrWhiteSpace(m.Mode))
            .TakeLast(ProgressSnapshot.MaxMistakes)
            .ToList();
        snapshot.Points = Math.Max(0, snapshot.Points);
        snapshot.AnswerStreak = Math.Max(0, snapshot.AnswerStreak);
        snapshot.Revision = Math.Max(0, snapshot.Revision);
        snapshot.Version = ProgressSnapshot.CurrentVersion;
        return snapshot;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stored progress has a newer format (version {Version}); not overwriting it")]
    private static partial void LogNewerFormat(ILogger logger, int version);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stored progress is not valid JSON; keeping a copy in {BackupKey} and starting fresh")]
    private static partial void LogBrokenJson(ILogger logger, Exception exception, string backupKey);
}
