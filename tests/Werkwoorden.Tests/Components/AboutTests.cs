using Bunit;
using Werkwoorden.Web.Components.Layout;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class AboutTests : BunitContext
{
    private string _linkedIn = "https://www.linkedin.com/in/example";

    public AboutTests()
    {
        Services.Configure<SiteInfo>(s => s.LinkedInUrl = _linkedIn);
        this.AddWerkwoorden();
    }

    [Fact]
    public void About_page_has_author_claude_storage_icons_and_date()
    {
        var cut = Render<Over>();

        Assert.Contains("Kostiantyn Markov", cut.Markup);
        Assert.Contains("with the help of Claude", cut.Markup);
        Assert.Equal("https://www.linkedin.com/in/example", cut.Find("#linkedin").GetAttribute("href"));
        Assert.Contains("localStorage", cut.Markup);
        Assert.Contains("OpenMoji", cut.Find("#icons").TextContent);
        Assert.Matches(@"\d{4}-\d{2}-\d{2}", cut.Find("#updated").TextContent);
    }

    [Fact]
    public void No_linkedin_link_without_an_address()
    {
        _linkedIn = "";

        Assert.Empty(Render<Over>().FindAll("#linkedin"));
    }

    [Fact]
    public void Footer_is_in_the_layout()
    {
        var cut = Render<MainLayout>(p => p.Add(l => l.Body, b => b.AddContent(0, "x")));

        var footer = cut.Find(".site-footer");
        Assert.Contains("© 2026 Kostiantyn Markov", footer.TextContent);
        Assert.Equal("/over", footer.QuerySelector("a")!.GetAttribute("href"));
    }
}
