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

    [Fact]
    public void Every_theory_text_is_safe_as_parsed()
    {
        var content = Werkwoorden.Content.ContentStore.Load();
        var texts = content.Uitleg.Select(u => ($"uitleg/nl/{u.Slug}.md", u.Markdown))
            .Concat(content.UitlegTranslations.Select(t => ($"uitleg/{t.Language}/{t.Slug}.md", t.Markdown)));

        var problems = texts.SelectMany(t => MarkdownRenderer.UnsafeParts(t.Item2).Select(p => $"{t.Item1}: {p}")).ToList();

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void A_reference_link_to_javascript_is_found()
    {
        var problems = MarkdownRenderer.UnsafeParts("Zie [hier][r].\n\n[r]: javascript:alert(1)\n");

        Assert.Contains(problems, p => p.StartsWith("link 'javascript:alert(1)'", StringComparison.Ordinal));
    }
}
