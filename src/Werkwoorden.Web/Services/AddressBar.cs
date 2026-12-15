using Microsoft.JSInterop;

namespace Werkwoorden.Web.Services;

/// <summary>
/// Keeps the browser's address in step with the page (search and filters, a new seed) so it can be
/// shared or reloaded, without a request to the server (second review, N-03 and N-07).
/// Pages read the address only when they start, so <see cref="Microsoft.AspNetCore.Components.NavigationManager.Uri"/>
/// may lag behind; nothing depends on it afterwards.
/// </summary>
public class AddressBar(IJSRuntime js, ILogger<AddressBar> logger) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    /// <summary>Replaces the current history entry with <paramref name="url"/> (a path with query).</summary>
    public virtual async Task ReplaceAsync(string url)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/url.js");
            await _module.InvokeVoidAsync("replace", url);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException)
        {
            // Only the address is not updated; the page itself is fine.
            logger.LogDebug(ex, "Updating the address to {Url} failed", url);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }

        GC.SuppressFinalize(this);
    }
}
