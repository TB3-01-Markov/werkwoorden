using Microsoft.JSInterop;

namespace Werkwoorden.Web.Services;

/// <summary>
/// localStorage of the visitor's browser. Only usable after the first render of an interactive
/// component (not during prerender); failures return null instead of throwing.
/// </summary>
public class BrowserStorage(IJSRuntime js)
{
    public const string LastSetKey = "werkwoorden.lastSet";

    public virtual async Task<string?> GetAsync(string key)
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException or JSDisconnectedException)
        {
            return null;
        }
    }

    public virtual async Task SetAsync(string key, string value)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", key, value);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException or JSDisconnectedException)
        {
            // Storage can be full or blocked (private mode); the site still works without it.
        }
    }

    public virtual async Task RemoveAsync(string key)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", key);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or TaskCanceledException or JSDisconnectedException)
        {
        }
    }
}
