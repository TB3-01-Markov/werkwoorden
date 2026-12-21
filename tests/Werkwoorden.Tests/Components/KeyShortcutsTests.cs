using Bunit;
using Werkwoorden.Web.Components.Shared;

namespace Werkwoorden.Tests.Components;

public class KeyShortcutsTests : BunitContext
{
    public KeyShortcutsTests() => this.AddWerkwoorden();

    [Fact]
    public async Task A_key_from_the_browser_reaches_the_page()
    {
        string? received = null;
        var cut = Render<KeyShortcuts>(p => p.Add(c => c.OnKey, (string key) => received = key));

        await cut.InvokeAsync(() => cut.Instance.Press("3"));

        Assert.Equal("3", received);
    }

    [Fact]
    public void Starts_listening_after_the_first_render_and_renders_nothing()
    {
        var module = JSInterop.SetupModule("./js/keys.js");
        module.SetupModule("listen", _ => true);

        var cut = Render<KeyShortcuts>(p => p.Add(c => c.OnKey, (string _) => { }));

        Assert.Empty(cut.Markup.Trim());
        module.VerifyInvoke("listen");
    }
}
