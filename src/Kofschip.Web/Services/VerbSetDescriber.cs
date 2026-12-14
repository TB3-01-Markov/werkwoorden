using Kofschip.Content;
using Kofschip.Domain.Exercises;

namespace Kofschip.Web.Services;

/// <summary>Human-readable name of a verb set ("Beweging en vervoer", "Random · 10").</summary>
public static class VerbSetDescriber
{
    public const string DefaultTheme = "basis";

    public static string Describe(VerbSetRequest request, ContentStore content, string language)
    {
        if (request.VerbIds.Count > 0)
        {
            return "Your selection";
        }

        if (request.Random)
        {
            return $"Random · {request.Count}";
        }

        if (request.Filter.Theme is { } themeId && request.Filter with { Theme = null } is { IsEmpty: true })
        {
            return content.FindTheme(themeId)?.Name(language) ?? themeId;
        }

        return request.IsEmpty ? content.FindTheme(DefaultTheme)?.Name(language) ?? DefaultTheme : "Filtered set";
    }

    /// <summary>The set from the URL; an empty URL falls back to the remembered set, then to the default theme.</summary>
    public static VerbSetRequest Resolve(string uri, string? remembered)
    {
        var request = VerbSetRequest.Parse(QueryReader.From(uri));
        if (!request.IsEmpty)
        {
            return request;
        }

        if (!string.IsNullOrWhiteSpace(remembered))
        {
            var stored = VerbSetRequest.Parse(QueryReader.From("?" + remembered));
            if (!stored.IsEmpty)
            {
                return stored;
            }
        }

        return VerbSetRequest.ForTheme(DefaultTheme);
    }
}
