using System.Collections.Concurrent;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Components;

namespace Werkwoorden.Web.Services;

/// <summary>
/// Renders theory Markdown. Supports ==marked== forms, ~~struck~~ wrong forms and {#anchor} ids on headings.
/// The output is safe even for careless content: raw HTML is disabled, attribute blocks keep only the id,
/// and links may only go to this site (/…, #…) or to https:// addresses. ContentValidator reports such
/// content to the author; this is the second line of defence.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseEmphasisExtras()
        .UseGenericAttributes()
        .DisableHtml()
        .Build();

    // Content does not change while the site runs: render each text once.
    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);

    public static MarkupString Render(string markdown) => new(Cache.GetOrAdd(markdown ?? string.Empty, ToSafeHtml));

    /// <summary>
    /// What the renderer would have to remove from <paramref name="markdown"/>: unsafe links (inline, reference
    /// and automatic) and attributes other than an id. The tests run this on every theory text, so content
    /// never relies on the second line of defence (second review, N-08).
    /// </summary>
    public static IReadOnlyList<string> UnsafeParts(string markdown)
    {
        var problems = new List<string>();
        foreach (var node in Markdown.Parse(markdown ?? string.Empty, Pipeline).Descendants())
        {
            if (node.TryGetAttributes() is { } attributes
                && (attributes.Classes is { Count: > 0 } || attributes.Properties is { Count: > 0 }))
            {
                problems.Add($"attributes on line {node.Line + 1}");
            }

            switch (node)
            {
                case LinkInline link when !Werkwoorden.Content.ContentValidator.IsSafeLink(link.Url):
                    problems.Add($"link '{link.Url}' on line {node.Line + 1}");
                    break;
                case AutolinkInline autolink when autolink.IsEmail || !Werkwoorden.Content.ContentValidator.IsSafeLink(autolink.Url):
                    problems.Add($"automatic link '{autolink.Url}' on line {node.Line + 1}");
                    break;
            }
        }

        return problems;
    }

    private static string ToSafeHtml(string markdown)
    {
        var document = Markdown.Parse(markdown, Pipeline);
        foreach (var node in document.Descendants())
        {
            if (node.TryGetAttributes() is { } attributes)
            {
                attributes.Classes?.Clear();
                attributes.Properties?.Clear();
            }

            switch (node)
            {
                case LinkInline link when !Werkwoorden.Content.ContentValidator.IsSafeLink(link.Url):
                    link.Url = "#";
                    break;
                case AutolinkInline autolink when autolink.IsEmail || !Werkwoorden.Content.ContentValidator.IsSafeLink(autolink.Url):
                    autolink.Url = "#";
                    break;
            }
        }

        return document.ToHtml(Pipeline);
    }
}
