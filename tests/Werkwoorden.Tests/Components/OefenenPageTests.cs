using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class OefenenPageTests : BunitContext
{
    public OefenenPageTests()
    {
        this.AddWerkwoorden();
    }

    [Fact]
    public void Lists_every_theme_with_its_verb_count()
    {
        var cut = Render<Oefenen>();

        var rows = cut.FindAll(".theme-tile");
        Assert.Equal(22, rows.Count);
        Assert.Contains(rows, r => r.TextContent.Contains("Daily routine") && r.TextContent.Contains("8 verbs"));
    }

    [Fact]
    public void Choosing_a_theme_updates_start_links_and_is_remembered()
    {
        var cut = Render<Oefenen>();

        cut.FindAll(".theme-tile").First(r => r.TextContent.Contains("Daily routine")).Click();

        Assert.Equal("/kiezen?thema=dagritme", cut.FindAll(".start-buttons a")[1].GetAttribute("href"));
        var call = JSInterop.VerifyInvoke("localStorage.setItem");
        Assert.Equal(BrowserStorage.LastSetKey, call.Arguments[0]);
        Assert.Equal("thema=dagritme", call.Arguments[1]);
    }

    [Fact]
    public void Every_theme_tile_has_a_picture()
    {
        var cut = Render<Oefenen>();

        Assert.All(cut.FindAll(".theme-tile"), tile => Assert.NotNull(tile.QuerySelector("img.theme-icon")));
    }

    [Fact]
    public void Double_click_on_a_tile_starts_kaarten_with_that_theme()
    {
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var cut = Render<Oefenen>();

        cut.Find(".theme-tile[data-theme=eten]").DoubleClick();

        Assert.EndsWith("/kaarten?thema=eten", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Double_click_starts_the_highlighted_mode()
    {
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        navigation.NavigateTo("/oefenen?mode=invullen");
        var cut = Render<Oefenen>();

        cut.Find(".theme-tile[data-theme=werk]").DoubleClick();

        Assert.EndsWith("/invullen?thema=werk", navigation.Uri, StringComparison.Ordinal);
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

public class OefenenRandomTests : BunitContext
{
    private static readonly string[] ExpectedVerbs = ["aankomen", "opstaan"];

    public OefenenRandomTests()
    {
        this.AddWerkwoorden();
    }

    [Fact]
    public void Random_tab_shows_a_set_of_10_or_20()
    {
        var cut = Render<Oefenen>();

        cut.Find("#tab-random").Click();
        Assert.Equal(10, cut.FindAll(".verb-chips li").Count);

        cut.FindAll(".count-option").First(b => b.TextContent == "20").Click();
        Assert.Equal(20, cut.FindAll(".verb-chips li").Count);
        Assert.StartsWith("/kaarten?set=willekeurig&n=20", cut.FindAll(".start-buttons a")[0].GetAttribute("href"));
    }

    [Fact]
    public void Another_set_changes_the_seed()
    {
        var cut = Render<Oefenen>();
        cut.Find("#tab-random").Click();
        var before = cut.FindAll(".start-buttons a")[0].GetAttribute("href");

        cut.Find("#another-set").Click();

        Assert.NotEqual(before, cut.FindAll(".start-buttons a")[0].GetAttribute("href"));
    }

    [Fact]
    public void Filters_apply_and_warn_when_fewer_than_8_verbs_match()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>()
            .NavigateTo("/oefenen?set=willekeurig&n=10&scheidbaar=1&onregelmatig=1&hulp=zijn");

        var cut = Render<Oefenen>();

        Assert.Contains("only", cut.Find(".warning").TextContent, StringComparison.OrdinalIgnoreCase);
        Assert.All(cut.FindAll(".verb-chips li"), li => Assert.Contains(li.TextContent, ExpectedVerbs));
    }

    [Fact]
    public void Irregular_only_keeps_only_irregular_verbs()
    {
        var store = Services.GetRequiredService<ContentStore>();
        var request = new VerbSetRequest { Random = true, Count = 20, IrregularOnly = true, Seed = 3 };

        var set = VerbSetPicker.Pick(store.Verbs, request);

        Assert.Equal(20, set.Verbs.Count);
        Assert.All(set.Verbs, v => Assert.True(v.IsIrregular));
    }
}
