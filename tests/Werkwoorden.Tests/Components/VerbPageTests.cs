using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class VerbPageTests : BunitContext
{
    public VerbPageTests()
    {
        Services.AddLocalization(o => o.ResourcesPath = "Resources");
        Services.AddSingleton(ContentStore.Load());
        Services.AddScoped<LanguageSettings>();
    }

    [Fact]
    public void Shows_icon_forms_translation_example_and_themes()
    {
        var cut = Render<VerbPage>(p => p.Add(x => x.Id, "lopen"));

        Assert.Equal("lopen", cut.Find("h1").TextContent);
        Assert.Equal("/icons/1F6B6.svg", cut.Find("img.verb-icon").GetAttribute("src"));
        Assert.Contains("to walk", cut.Find(".translation").TextContent);
        Assert.Contains("heeft gelopen", cut.Markup);
        Assert.Contains("is gelopen", cut.Markup);
        Assert.Equal("liep", cut.Find(".example mark").TextContent);
        Assert.Contains(cut.FindAll(".theme-links a"), a => a.GetAttribute("href") == "/werkwoorden?thema=beweging");
    }

    [Fact]
    public void Unknown_verb_triggers_not_found()
    {
        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var notFound = false;
        nav.OnNotFound += (_, _) => notFound = true;

        Render<VerbPage>(p => p.Add(x => x.Id, "xyzzy"));

        Assert.True(notFound);
    }

    [Fact]
    public void Not_found_page_offers_search()
    {
        var cut = Render<NotFound>();

        Assert.Equal("/werkwoorden", cut.Find("form").GetAttribute("action"));
        Assert.Equal("q", cut.Find("form input").GetAttribute("name"));
    }
}
