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
public sealed class BrowserProgressStore(BrowserStorage storage, ILogger<BrowserProgressStore> logger) : IProgressStore
{
    public const string Key = BrowserStorage.ProgressKey;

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
            if (snapshot is null || snapshot.Version > ProgressSnapshot.CurrentVersion)
            {
                logger.LogWarning("Stored progress has an unknown format (version {Version}); starting fresh", snapshot?.Version);
                return ProgressLoad.Empty();
            }

            return new ProgressLoad(LoadStatus.Loaded, Normalize(snapshot));
        }
        catch (JsonException ex)
        {
            // Broken JSON cannot be repaired; a fresh start is better than a broken site (D-61).
            logger.LogWarning(ex, "Stored progress is not valid JSON; starting fresh");
            return ProgressLoad.Empty();
        }
    }

    public Task SaveAsync(ProgressSnapshot snapshot) =>
        storage.SetAsync(Key, Serialize(snapshot));

    public Task ClearAsync() => storage.RemoveAsync(Key);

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
}
