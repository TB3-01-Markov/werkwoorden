using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class UitlegPageTests : BunitContext
{
    private readonly LanguageSettings _languages = new() { InterfaceLanguage = "ru" };

    public UitlegPageTests()
    {
        Services.AddLocalization(o => o.ResourcesPath = "Resources");
        Services.AddSingleton(ContentStore.Load());
        Services.AddSingleton(_languages);
    }

    [Fact]
    public void Section_renders_dutch_with_anchors_and_marked_forms()
    {
        var cut = Render<UitlegSectionPage>(p => p.Add(x => x.Slug, "kofschip"));

        Assert.Equal("nl", cut.Find("article").GetAttribute("lang"));
        Assert.NotNull(cut.Find("h2#z-en-v"));
        Assert.Contains(cut.FindAll("mark"), m => m.TextContent == "verhuisde");
    }

    [Fact]
    public void Translate_button_switches_to_reviewed_translation()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/uitleg/kofschip?vertaling=1");

        var cut = Render<UitlegSectionPage>(p => p.Add(x => x.Slug, "kofschip"));

        Assert.Equal("ru", cut.Find("article").GetAttribute("lang"));
        Assert.Equal("Nederlands", cut.Find(".translate-toggle").TextContent.Trim());
        Assert.NotNull(cut.Find("h2#z-en-v"));
    }

    [Fact]
    public void No_translate_button_for_dutch_interface()
    {
        _languages.InterfaceLanguage = "nl";

        var cut = Render<UitlegSectionPage>(p => p.Add(x => x.Slug, "kofschip"));

        Assert.Empty(cut.FindAll(".translate-toggle"));
    }

    [Fact]
    public void Index_lists_all_sections()
    {
        var cut = Render<Uitleg>();

        Assert.Equal(6, cut.FindAll(".uitleg-list li").Count);
    }
}
