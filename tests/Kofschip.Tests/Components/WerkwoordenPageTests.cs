using Bunit;
using Kofschip.Content;
using Kofschip.Web.Components.Pages;
using Kofschip.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Kofschip.Tests.Components;

public class WerkwoordenPageTests : BunitContext
{
    public WerkwoordenPageTests()
    {
        Services.AddSingleton(ContentStore.Load());
        Services.AddScoped<LanguageSettings>();
    }

    [Fact]
    public void Typing_filters_the_table()
    {
        var cut = Render<Werkwoorden>();

        cut.Find("#verb-search").Input("liep");

        var rows = cut.FindAll("tbody tr");
        Assert.Equal("lopen", rows[0].QuerySelector("th a")!.TextContent);
    }

    [Fact]
    public void No_result_shows_message_and_link_to_full_list()
    {
        var cut = Render<Werkwoorden>();

        cut.Find("#verb-search").Input("xyzzy");
        Assert.Contains("No verb found", cut.Markup);

        cut.Find(".empty-result button").Click();
        Assert.True(cut.FindAll("tbody tr").Count > 100);
    }
}
