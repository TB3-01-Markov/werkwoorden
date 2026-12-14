using Microsoft.AspNetCore.WebUtilities;

namespace Werkwoorden.Web.Services;

/// <summary>Reads query-string values from an absolute or relative URI.</summary>
public static class QueryReader
{
    public static Func<string, string?> From(string uri)
    {
        var index = uri.IndexOf('?', StringComparison.Ordinal);
        var values = index < 0
            ? new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>()
            : QueryHelpers.ParseQuery(uri[index..]);
        return key => values.TryGetValue(key, out var value) ? value.ToString() : null;
    }
}
