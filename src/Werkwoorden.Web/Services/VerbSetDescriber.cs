using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Microsoft.Extensions.Localization;

namespace Werkwoorden.Web.Services;

/// <summary>Human-readable name of a verb set ("Beweging en vervoer", "Random · 10").</summary>
public static class VerbSetDescriber
{
    public const string DefaultTheme = "basis";

    public static string Describe(VerbSetRequest request, ContentStore content, string language, IStringLocalizer localizer)
    {
        if (request.VerbIds.Count > 0)
        {
            return localizer["Set_Selection"];
        }

        if (request.Random)
        {
            return localizer["Set_Random", request.Count];
        }

        if (request.Filter.Theme is { } themeId && request.Filter with { Theme = null } is { IsEmpty: true })
        {
            return content.FindTheme(themeId)?.Name(language) ?? themeId;
        }

        return request.IsEmpty ? content.FindTheme(DefaultTheme)?.Name(language) ?? DefaultTheme : localizer["Set_Filtered"];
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
