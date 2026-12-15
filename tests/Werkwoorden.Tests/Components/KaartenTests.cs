using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Components.Shared;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class KaartenTests : BunitContext
{
    public KaartenTests()
    {
        this.AddWerkwoorden();
    }

    private Flashcard Card(string id) => new(Services.GetRequiredService<ContentStore>().FindVerb(id)!);

    [Fact]
    public void Card_cycles_picture_infinitive_imperfectum_perfectum_plusquamperfectum()
    {
        var cut = Render<VerbCard>(p => p.Add(c => c.Card, Card("lopen")));
        var labels = new List<string>();
        var bodies = new List<string>();

        for (var i = 0; i < 6; i++)
        {
            labels.Add(cut.Find(".side-label").TextContent);
            bodies.Add(cut.Find(".side-body").TextContent);
            cut.Find(".verb-card-face").Click();
        }

        Assert.Equal(["Picture", "Infinitief", "Imperfectum", "Perfectum", "Plusquamperfectum", "Picture"], labels);
        Assert.Contains("liep", bodies[2]);
        Assert.Contains("liepen", bodies[2]);
        Assert.Contains("heeft", bodies[3]);
        Assert.Contains("is", bodies[3]);
        Assert.Contains("gelopen", bodies[3]);
        Assert.Contains("had", bodies[4]);
        Assert.Contains("was", bodies[4]);
    }

    [Fact]
    public void Every_side_shows_five_dots_with_the_current_one_on()
    {
        var cut = Render<VerbCard>(p => p.Add(c => c.Card, Card("lopen")));
        cut.Find(".verb-card-face").Click();

        var dots = cut.FindAll(".dot");
        Assert.Equal(5, dots.Count);
        Assert.Contains("on", dots[1].ClassList);
    }

    [Fact]
    public void Card_is_a_button_so_enter_and_space_work()
    {
        var cut = Render<VerbCard>(p => p.Add(c => c.Card, Card("lopen")));

        Assert.Equal("BUTTON", cut.Find(".verb-card-face").TagName);
    }

    [Fact]
    public void Hebben_and_zijn_differ_on_the_perfectum_side()
    {
        var card = Card("lopen");
        card.Show(CardSide.Perfectum);

        var cut = Render<VerbCard>(p => p.Add(c => c.Card, card));

        Assert.NotNull(cut.Find(".aux-hebben svg[aria-label=hebben]"));
        Assert.NotNull(cut.Find(".aux-zijn svg[aria-label=zijn]"));
    }

    [Fact]
    public void Page_shows_the_theme_from_the_url()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/kaarten?thema=dagritme");

        var cut = Render<Kaarten>();

        Assert.Equal(8, cut.FindAll(".verb-card").Count);
        Assert.Contains("Daily routine · 8", cut.Find(".set-bar").TextContent);
    }
}

public class KaartenToolbarTests : BunitContext
{
    public KaartenToolbarTests()
    {
        this.AddWerkwoorden("/kaarten?thema=dagritme");
    }

    [Fact]
    public void Toolbar_turns_all_cards_to_one_side()
    {
        var cut = Render<Kaarten>();

        cut.FindAll(".side-switch button").First(b => b.TextContent.Trim() == "Perfectum").Click();

        Assert.All(cut.FindAll(".side-label"), l => Assert.Equal("Perfectum", l.TextContent));
        Assert.Equal("true", cut.FindAll(".side-switch button").First(b => b.TextContent.Trim() == "Perfectum").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void Flipping_one_card_clears_the_common_side()
    {
        var cut = Render<Kaarten>();

        cut.FindAll(".verb-card-face")[0].Click();

        Assert.All(cut.FindAll(".side-switch button"), b => Assert.Equal("false", b.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void Shuffle_keeps_the_same_verbs()
    {
        var cut = Render<Kaarten>();
        var before = cut.FindAll(".verb-card-face").Select(b => b.GetAttribute("aria-label")).Order().ToList();

        cut.Find("#shuffle").Click();

        Assert.Equal(before, cut.FindAll(".verb-card-face").Select(b => b.GetAttribute("aria-label")).Order().ToList());
    }

    [Fact]
    public void Set_bar_links_to_the_set_picker()
    {
        var cut = Render<Kaarten>();

        Assert.StartsWith("/oefenen?mode=kaarten&thema=dagritme", cut.Find(".set-bar").GetAttribute("href"));
    }
}

public class KaartenSelfCheckTests : BunitContext
{
    private readonly InMemoryProgressStore _progress;

    public KaartenSelfCheckTests()
    {
        _progress = this.AddWerkwoorden("/kaarten?thema=dagritme");
    }

    [Fact]
    public void Knew_and_didnt_know_appear_only_after_all_forms()
    {
        var cut = Render<Kaarten>();
        Assert.Empty(cut.FindAll(".self-check"));

        for (var i = 0; i < 4; i++)
        {
            cut.FindAll(".verb-card-face")[0].Click();
        }

        Assert.Single(cut.FindAll(".self-check"));
    }

    [Fact]
    public void Didnt_know_puts_the_verb_on_the_mistake_list()
    {
        var cut = Render<Kaarten>();
        cut.FindAll(".side-switch button").Last().Click();

        var first = cut.FindAll(".verb-card-face")[0].GetAttribute("aria-label")!.Split(':')[0].Replace("zich ", "");
        cut.FindAll(".self-check .didnt")[0].Click();

        var mistake = Assert.Single(_progress.Saved.Mistakes);
        Assert.Equal(first, mistake.VerbId);
        Assert.Equal("kaarten", mistake.Mode);
    }

    [Fact]
    public void Summary_shows_knew_x_of_y_when_all_cards_are_marked()
    {
        var cut = Render<Kaarten>();
        cut.FindAll(".side-switch button").Last().Click();

        cut.FindAll(".self-check .didnt")[0].Click();
        while (cut.FindAll(".self-check .knew").Count > 0)
        {
            cut.FindAll(".self-check .knew")[0].Click();
        }

        Assert.Equal("Knew 7 of 8", cut.Find(".summary h2").TextContent);
    }
}

public class KaartenPictureTests : BunitContext
{
    public KaartenPictureTests()
    {
        this.AddWerkwoorden();
    }

    private Flashcard Card(string id) => new(Services.GetRequiredService<ContentStore>().FindVerb(id)!);

    [Fact]
    public void Verb_with_icon_shows_the_icon_with_a_text_alternative()
    {
        var cut = Render<VerbCard>(p => p.Add(c => c.Card, Card("lopen")).Add(c => c.TranslationLanguage, "ru"));

        var img = cut.Find(".side-picture img");
        Assert.Equal("/icons/1F6B6.svg", img.GetAttribute("src"));
        Assert.Equal("идти, ходить", img.GetAttribute("alt"));
    }

    [Fact]
    public void Verb_without_icon_shows_the_translation_in_the_translation_language()
    {
        // Every verb in the content has an icon now; the card still works for a new verb without one.
        var withoutIcon = Services.GetRequiredService<ContentStore>().FindVerb("zijn")! with { Icon = null };

        var cut = Render<VerbCard>(p => p.Add(c => c.Card, new Flashcard(withoutIcon)).Add(c => c.TranslationLanguage, "de"));

        Assert.Empty(cut.FindAll(".side-picture img"));
        Assert.Equal(Services.GetRequiredService<ContentStore>().Translation(withoutIcon.Id, "de"), cut.Find(".form-translation").TextContent);
    }

    [Fact]
    public void Every_verb_has_an_icon() =>
        Assert.Empty(Services.GetRequiredService<ContentStore>().Verbs.Where(v => v.Icon is null).Select(v => v.Id));

    [Fact]
    public void Every_icon_file_in_content_exists()
    {
        var store = Services.GetRequiredService<ContentStore>();

        Assert.All(store.Themes, t =>
            Assert.True(t.Icon is not null && File.Exists(Path.Combine(FindIconDirectory(), $"{t.Icon}.svg")), t.Id));

        Assert.All(store.Verbs.Where(v => v.Icon is not null), v =>
            Assert.True(File.Exists(Path.Combine(FindIconDirectory(), $"{v.Icon}.svg")), v.Id));
    }

    internal static string FindIconDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Werkwoorden.slnx")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir!.FullName, "src", "Werkwoorden.Web", "wwwroot", "icons");
    }
}

public class ExercisePageSetTests : BunitContext
{
    public ExercisePageSetTests()
    {
        this.AddWerkwoorden("/kaarten");
    }

    [Fact]
    public void Without_a_set_in_the_url_the_remembered_set_is_used()
    {
        JSInterop.Setup<string?>("localStorage.getItem", BrowserStorage.LastSetKey).SetResult("thema=dagritme");

        var cut = Render<Kaarten>();

        cut.WaitForAssertion(() => Assert.Equal(8, cut.FindAll(".verb-card").Count));
    }

    [Fact]
    public void Without_any_set_the_default_theme_is_used()
    {
        var cut = Render<Invullen>();

        cut.WaitForAssertion(() => Assert.Contains("Een drukke week", cut.Find(".page-intro p").TextContent));
    }
}
