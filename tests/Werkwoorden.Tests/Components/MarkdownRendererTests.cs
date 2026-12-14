using Werkwoorden.Web.Services;

namespace Werkwoorden.Tests.Components;

public class MarkdownRendererTests
{
    [Fact]
    public void Anchors_marks_and_safe_links_stay()
    {
        var html = MarkdownRenderer.Render("## Zijn {#zijn}\n\n==liep== ~~loopte~~ [tijden](/uitleg/tijden#perfectum)").Value;

        Assert.Contains("<h2 id=\"zijn\">", html, StringComparison.Ordinal);
        Assert.Contains("<mark>liep</mark>", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/uitleg/tijden#perfectum\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("## Kop {onclick=alert(1)}", "onclick")]
    [InlineData("[klik](javascript:alert(1))", "javascript:")]
    [InlineData("<javascript:alert(1)>", "javascript:")]
    [InlineData("<b onmouseover=x>hi</b>", "<b")]
    public void Unsafe_content_never_reaches_the_page(string markdown, string forbidden)
    {
        var html = MarkdownRenderer.Render(markdown).Value;

        Assert.DoesNotContain(forbidden, html, StringComparison.OrdinalIgnoreCase);
    }
}
