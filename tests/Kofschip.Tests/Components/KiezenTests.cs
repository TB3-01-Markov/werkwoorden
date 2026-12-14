using Bunit;
using Kofschip.Web.Components.Pages;

namespace Kofschip.Tests.Components;

public class KiezenTests : BunitContext
{
    public KiezenTests()
    {
        this.AddKofschip("/kiezen?thema=beweging&seed=11");
    }

    [Fact]
    public void Shows_a_sentence_with_a_gap_and_four_options()
    {
        var cut = Render<Kiezen>();

        Assert.Single(cut.FindAll(".sentence .gap"));
        Assert.Equal(4, cut.FindAll(".option").Count);
        Assert.Equal("1 / 10", cut.Find(".exercise-count").TextContent.Trim());
    }

    [Fact]
    public void Series_is_ten_questions()
    {
        var cut = Render<Kiezen>();

        for (var i = 0; i < 10; i++)
        {
            cut.FindAll(".option")[0].Click();
        }

        Assert.NotNull(cut.Find(".summary"));
    }
}
