using Bunit;
using Kofschip.Content;
using Kofschip.Domain.Exercises;
using Kofschip.Web.Components.Pages;
using Kofschip.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Kofschip.Tests.Components;

public class OefenenPageTests : BunitContext
{
    public OefenenPageTests()
    {
        Services.AddSingleton(ContentStore.Load());
        Services.AddScoped<LanguageSettings>();
        Services.AddScoped<BrowserStorage>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Lists_every_theme_with_its_verb_count()
    {
        var cut = Render<Oefenen>();

        var rows = cut.FindAll(".theme-row");
        Assert.Equal(22, rows.Count);
        Assert.Contains(rows, r => r.TextContent.Contains("Daily routine") && r.TextContent.Contains("8 verbs"));
    }

    [Fact]
    public void Choosing_a_theme_updates_start_links_and_is_remembered()
    {
        var cut = Render<Oefenen>();

        cut.FindAll(".theme-row").First(r => r.TextContent.Contains("Daily routine")).Click();

        Assert.Equal("/kiezen?thema=dagritme", cut.FindAll(".start-buttons a")[1].GetAttribute("href"));
        var call = JSInterop.VerifyInvoke("localStorage.setItem");
        Assert.Equal(BrowserStorage.LastSetKey, call.Arguments[0]);
        Assert.Equal("thema=dagritme", call.Arguments[1]);
    }

    [Fact]
    public void Remembered_theme_is_used_when_url_has_none()
    {
        JSInterop.Setup<string?>("localStorage.getItem", BrowserStorage.LastSetKey).SetResult("thema=werk");

        var cut = Render<Oefenen>();

        cut.WaitForAssertion(() =>
            Assert.Equal("/kaarten?thema=werk", cut.FindAll(".start-buttons a")[0].GetAttribute("href")));
    }

    [Fact]
    public void Url_without_set_falls_back_to_default_theme()
    {
        Assert.Equal("basis", VerbSetDescriber.Resolve("http://x/kaarten", null).Filter.Theme);
        Assert.Equal("werk", VerbSetDescriber.Resolve("http://x/kaarten", "thema=werk").Filter.Theme);
        Assert.Equal("eten", VerbSetDescriber.Resolve("http://x/kaarten?thema=eten", "thema=werk").Filter.Theme);
    }
}
