using System.Reflection;

namespace Werkwoorden.Web.Services;

/// <summary>Facts about the site for the About page and the footer (section "Site" in appsettings).</summary>
public sealed class SiteInfo
{
    public string Author { get; set; } = "Kostiantyn Markov";

    /// <summary>Year in the footer's copyright line.</summary>
    public int FirstYear { get; set; } = 2026;

    /// <summary>Empty = no LinkedIn link is shown.</summary>
    public string LinkedInUrl { get; set; } = string.Empty;

    public string SisterProjectUrl { get; set; } = string.Empty;

    public static string BuildDate { get; } =
        typeof(SiteInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "BuildDate")?.Value ?? string.Empty;
}
