namespace Werkwoorden.Content;

/// <summary>A theory section in simple Dutch (A2): <c>Data/uitleg/nl/{slug}.md</c>.</summary>
public sealed record UitlegSection(string Slug, string Title, int Order, int Version, string Markdown);

/// <summary>
/// A reviewed translation of a theory section: <c>Data/uitleg/{language}/{slug}.md</c>.
/// <see cref="SourceVersion"/> is the version of the Dutch text it was translated from;
/// <see cref="ReviewedBy"/> is "ai" or "human".
/// </summary>
public sealed record UitlegTranslation(
    string Slug,
    string Language,
    string Title,
    int SourceVersion,
    string ReviewedBy,
    string Markdown);

/// <summary>Reads a Markdown file with a simple "---" front-matter block of key: value lines.</summary>
internal static class FrontMatter
{
    public static (IReadOnlyDictionary<string, string> Fields, string Body) Parse(string text, string fileName)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (!normalized.StartsWith("---\n", StringComparison.Ordinal))
        {
            throw new ContentException($"{fileName}: missing front matter (---).");
        }

        var end = normalized.IndexOf("\n---\n", 4, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new ContentException($"{fileName}: front matter is not closed (---).");
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in normalized[4..end].Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                fields[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
        }

        return (fields, normalized[(end + 5)..].Trim() + "\n");
    }

    public static string Required(IReadOnlyDictionary<string, string> fields, string key, string fileName) =>
        fields.TryGetValue(key, out var value) && value.Length > 0
            ? value
            : throw new ContentException($"{fileName}: front matter has no '{key}'.");

    public static int RequiredInt(IReadOnlyDictionary<string, string> fields, string key, string fileName) =>
        int.TryParse(Required(fields, key, fileName), out var value)
            ? value
            : throw new ContentException($"{fileName}: '{key}' must be a number.");
}
