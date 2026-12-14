using Markdig;
using Microsoft.AspNetCore.Components;

namespace Werkwoorden.Web.Services;

/// <summary>
/// Renders theory Markdown. Supports ==marked== forms, ~~struck~~ wrong forms and {#anchor} ids on headings.
/// Raw HTML in content is disabled.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseEmphasisExtras()
        .UseGenericAttributes()
        .DisableHtml()
        .Build();

    public static MarkupString Render(string markdown) => new(Markdown.ToHtml(markdown, Pipeline));
}
