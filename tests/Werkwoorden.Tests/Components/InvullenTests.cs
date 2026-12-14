using Bunit;
using Werkwoorden.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class InvullenTests : BunitContext
{
    public InvullenTests()
    {
        this.AddWerkwoorden("/invullen?thema=beweging");
    }

    [Fact]
    public void Text_has_fields_with_the_infinitive_in_brackets()
    {
        var cut = Render<Invullen>();

        Assert.Equal(10, cut.FindAll(".gap-input").Count);
        Assert.Equal(5, cut.FindAll(".infinitive").Count);
        Assert.Equal("(lopen)", cut.FindAll(".infinitive")[1].TextContent);
    }

    [Fact]
    public void Perfectum_has_two_fields_in_their_places()
    {
        var cut = Render<Invullen>();

        var text = cut.Find(".invullen-text").InnerHtml;
        Assert.True(text.IndexOf("id=\"field-2\"", StringComparison.Ordinal) < text.IndexOf("van het station", StringComparison.Ordinal));
        Assert.True(text.IndexOf("id=\"field-3\"", StringComparison.Ordinal) > text.IndexOf("naar het centrum", StringComparison.Ordinal));
    }

    [Fact]
    public void Fields_have_no_autocorrect_or_capitalization()
    {
        var cut = Render<Invullen>();

        Assert.All(cut.FindAll(".gap-input"), input =>
        {
            Assert.Equal("off", input.GetAttribute("autocorrect"));
            Assert.Equal("none", input.GetAttribute("autocapitalize"));
            Assert.Equal("false", input.GetAttribute("spellcheck"));
            Assert.Null(input.GetAttribute("tabindex"));
        });
    }

    [Fact]
    public void Hint_shows_the_first_letter()
    {
        var cut = Render<Invullen>();

        cut.FindAll(".hint-btn")[1].Click();

        Assert.Equal("b…", cut.Find("#field-2").GetAttribute("placeholder"));
        Assert.Equal("g…", cut.Find("#field-3").GetAttribute("placeholder"));
    }

    [Fact]
    public void Separable_verb_in_imperfectum_has_two_fields()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/invullen?thema=dagritme");
        var cut = Render<Invullen>();

        Assert.Contains("stond", TestServices.TextAnswers("dagritme", 0));
        Assert.Contains("op", TestServices.TextAnswers("dagritme", 1));
    }
}

public class InvullenCheckTests : BunitContext
{
    private readonly InMemoryProgressStore _progress;

    public InvullenCheckTests()
    {
        _progress = this.AddWerkwoorden("/invullen?thema=eten");
    }

    private static void Fill(IRenderedComponent<Invullen> cut, int count, Func<int, string> value)
    {
        for (var f = 0; f < count; f++)
        {
            cut.Find($"#field-{f}").Input(value(f));
        }
    }

    [Fact]
    public void Correct_fields_are_green_and_wrong_ones_struck_through_with_the_correct_form()
    {
        var cut = Render<Invullen>();
        var count = cut.FindAll(".gap-input").Count;
        Fill(cut, count, f => f == 1 ? "gekookd" : TestServices.TextAnswers("eten", f)[0]);

        cut.Find("#check").Click();

        Assert.Contains("ok-answer", cut.Find("#field-0").ClassList);
        Assert.Equal("gekookd", cut.Find("#field-1 s").TextContent.Replace("wrong: ", ""));
        Assert.Equal("gekookt", cut.Find("#field-1 .ok-answer").TextContent.Replace("correct: ", ""));
        Assert.Contains($"{count - 1} of {count} correct", cut.Find(".result-line").TextContent);
        Assert.Single(_progress.Saved.Mistakes);
    }

    [Fact]
    public void Perfect_text_gets_the_bonus_and_next_needs_a_button()
    {
        var cut = Render<Invullen>();
        var count = cut.FindAll(".gap-input").Count;
        Fill(cut, count, f => TestServices.TextAnswers("eten", f)[0].ToUpperInvariant() + "  ");

        cut.Find("#check").Click();

        Assert.Contains("no mistakes", cut.Find(".result-line").TextContent);
        Assert.True(_progress.Saved.Points >= count * 2 + 3);
        Assert.NotNull(cut.Find(".summary"));
    }

    [Fact]
    public async Task Double_click_on_check_counts_the_text_once()
    {
        var cut = Render<Invullen>();
        var count = cut.FindAll(".gap-input").Count;
        Fill(cut, count, f => TestServices.TextAnswers("eten", f)[0]);

        cut.Find("#check").Click();
        var points = _progress.Saved.Points;
        await TestServices.SecondClick(cut, "Check");

        Assert.Equal(points, _progress.Saved.Points);
        Assert.Equal(1, _progress.Saves);
    }

    [Fact]
    public async Task Double_click_on_next_text_does_not_skip_or_crash()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/invullen?set=willekeurig&n=10&seed=3");
        var cut = Render<Invullen>();
        cut.Find("#check").Click();
        var first = cut.Find(".invullen-text").TextContent;

        cut.Find("#next-text").Click();
        await TestServices.SecondClick(cut, "NextText");

        Assert.NotEqual(first, cut.Find(".invullen-text").TextContent);
        Assert.NotNull(cut.Find("#check"));
        Assert.Contains("Text 2 of", cut.Markup);
    }
}
