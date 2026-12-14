using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class WerkwoordenPageTests : BunitContext
{
    public WerkwoordenPageTests()
    {
        this.AddWerkwoorden();
    }

    [Fact]
    public void Typing_filters_the_table()
    {
        var cut = Render<Werkwoordenlijst>();

        cut.Find("#verb-search").Input("liep");

        var rows = cut.FindAll("tbody tr");
        Assert.Equal("lopen", rows[0].QuerySelector("th a")!.TextContent);
    }

    [Fact]
    public void No_result_shows_message_and_link_to_full_list()
    {
        var cut = Render<Werkwoordenlijst>();

        cut.Find("#verb-search").Input("xyzzy");
        Assert.Contains("No verb found", cut.Markup);

        cut.Find(".empty-result button").Click();
        Assert.True(cut.FindAll("tbody tr").Count > 100);
    }
}

public class WerkwoordenFilterTests : BunitContext
{
    public WerkwoordenFilterTests()
    {
        this.AddWerkwoorden();
    }

    [Fact]
    public void Filters_are_read_from_the_url_and_learn_links_keep_them()
    {
        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        nav.NavigateTo("/werkwoorden?thema=beweging&hulp=zijn");

        var cut = Render<Werkwoordenlijst>();

        Assert.All(cut.FindAll("tbody tr th a"), a => Assert.NotEqual("bewegen", a.TextContent));
        Assert.Contains(cut.FindAll(".learn-bar a"), a => a.GetAttribute("href") == "/kaarten?thema=beweging&hulp=zijn");
    }

    [Fact]
    public void Changing_a_filter_updates_the_url_without_navigating()
    {
        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var before = nav.Uri;
        var cut = Render<Werkwoordenlijst>();

        cut.Find("#filter-type").Change("onregelmatig");
        cut.Find("input[type=search]").Input("liep");

        // The address bar changes; no navigation (it would reload the whole page from the server).
        var address = Services.GetRequiredService<RecordingAddressBar>();
        Assert.Equal(["/werkwoorden?type=onregelmatig", "/werkwoorden?type=onregelmatig&q=liep"], address.Urls);
        Assert.Equal(before, nav.Uri);
    }
}
