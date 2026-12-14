using System.Text.Json;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Web.Services;

namespace Werkwoorden.Web.Progress;

/// <summary>
/// Guest progress as JSON in localStorage, with a format version. Unreadable or newer-format data
/// is ignored (the learner starts fresh) instead of breaking the page.
/// </summary>
public sealed class BrowserProgressStore(BrowserStorage storage) : IProgressStore
{
    public const string Key = "werkwoorden.progress";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ProgressSnapshot> LoadAsync()
    {
        var json = await storage.GetAsync(Key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ProgressSnapshot();
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<ProgressSnapshot>(json, Json);
            return snapshot is { Version: <= ProgressSnapshot.CurrentVersion } ? Normalize(snapshot) : new ProgressSnapshot();
        }
        catch (JsonException)
        {
            return new ProgressSnapshot();
        }
    }

    public Task SaveAsync(ProgressSnapshot snapshot) =>
        storage.SetAsync(Key, JsonSerializer.Serialize(snapshot, Json));

    public Task ClearAsync() => storage.RemoveAsync(Key);

    private static ProgressSnapshot Normalize(ProgressSnapshot snapshot)
    {
        snapshot.Verbs = new Dictionary<string, VerbStat>(snapshot.Verbs ?? [], StringComparer.Ordinal);
        snapshot.Mistakes ??= [];
        snapshot.Version = ProgressSnapshot.CurrentVersion;
        return snapshot;
    }
}
