using Microsoft.JSInterop;

namespace Werkwoorden.Web.Services;

public enum StorageStatus
{
    Found,
    Missing,

    /// <summary>The value could not be read (connection, browser or size problem). Not the same as "missing".</summary>
    Failed,
}

public sealed record StorageRead(StorageStatus Status, string? Value);

/// <summary>
/// localStorage of the visitor's browser. Only usable after the first render of an interactive
/// component (not during prerender). Small settings fail soft (null); large values report
/// <see cref="StorageStatus.Failed"/> so that callers never mistake an error for "no data".
/// </summary>
public partial class BrowserStorage(IJSRuntime js, ILogger<BrowserStorage> logger)
{
    public const string LastSetKey = "werkwoorden.lastSet";
    public const string AutoNextKey = "werkwoorden.kiezen.autoNext";
    public const string ProgressKey = "werkwoorden.progress";

    /// <summary>Upper bound for a value read as a stream (progress is far smaller).</summary>
    public const long MaxLargeValueBytes = 4_000_000;

    private IJSObjectReference? _module;

    /// <summary>A small value (a setting). Null when missing or unreadable.</summary>
    public virtual async Task<string?> GetAsync(string key)
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            LogReadFailed(logger, ex, key);
            return null;
        }
    }

    /// <summary>A value of any size, read as a byte stream; tells "missing" and "failed" apart.</summary>
    public virtual async Task<StorageRead> ReadLargeAsync(string key)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference?>("import", "./js/storage.js");
            if (_module is null)
            {
                return new StorageRead(StorageStatus.Failed, null);
            }

            var bytes = await _module.InvokeAsync<IJSStreamReference>("getBytes", key);
            await using var stream = await bytes.OpenReadStreamAsync(MaxLargeValueBytes);
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            var text = await reader.ReadToEndAsync();

            // storage.js prefixes a marker byte: "0" = missing, "1" = value follows.
            return text.StartsWith('1')
                ? new StorageRead(StorageStatus.Found, text[1..])
                : new StorageRead(StorageStatus.Missing, null);
        }
        catch (Exception ex) when (IsStorageFailure(ex) || ex is IOException)
        {
            LogLargeReadFailed(logger, ex, key);
            return new StorageRead(StorageStatus.Failed, null);
        }
    }

    /// <summary>Writes a value; false when the browser refused it (storage full or blocked, page gone).</summary>
    public virtual async Task<bool> SetAsync(string key, string value)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", key, value);
            return true;
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            // Storage can be full or blocked (private mode); the site still works without it.
            LogWriteFailed(logger, ex, key);
            return false;
        }
    }

    public virtual async Task RemoveAsync(string key)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", key);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            LogRemoveFailed(logger, ex, key);
        }
    }

    private static bool IsStorageFailure(Exception ex) =>
        ex is JSException or InvalidOperationException or OperationCanceledException or JSDisconnectedException;

    // Source-generated logging: no boxing or message formatting when the level is off.
    [LoggerMessage(Level = LogLevel.Debug, Message = "Reading {Key} from localStorage failed")]
    private static partial void LogReadFailed(ILogger logger, Exception exception, string key);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading {Key} from localStorage failed")]
    private static partial void LogLargeReadFailed(ILogger logger, Exception exception, string key);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Writing {Key} to localStorage failed")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string key);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Removing {Key} from localStorage failed")]
    private static partial void LogRemoveFailed(ILogger logger, Exception exception, string key);
}
