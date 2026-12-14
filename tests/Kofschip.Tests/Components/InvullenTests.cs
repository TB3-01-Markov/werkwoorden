using Bunit;
using Kofschip.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Kofschip.Tests.Components;

public class InvullenTests : BunitContext
{
    public InvullenTests()
    {
        this.AddKofschip("/invullen?thema=beweging");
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

        Assert.Contains("stond", cut.Instance.AnswersFor(0));
        Assert.Contains("op", cut.Instance.AnswersFor(1));
    }
}
