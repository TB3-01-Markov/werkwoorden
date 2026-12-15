using System.Globalization;
using System.Text;

namespace Werkwoorden.Domain.Text;

/// <summary>Normalization shared by search and answer checking.</summary>
public static class TextNormalizer
{
    /// <summary>
    /// Trims, collapses inner whitespace and lower-cases. Diacritics are kept, in composed form (NFC):
    /// "ë" typed as e + U+0308 (some keyboards, text pasted from macOS) is the same answer as "ë" (N-06).
    /// </summary>
    public static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        var space = false;
        foreach (var ch in value.Trim().Normalize(NormalizationForm.FormC))
        {
            if (char.IsWhiteSpace(ch))
            {
                space = true;
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(char.ToLowerInvariant(ch));
        }

        return builder.ToString();
    }

    /// <summary><see cref="Clean"/> plus removal of diacritics: "geëindigd" → "geeindigd", "ё" → "е".</summary>
    public static string Fold(string? value)
    {
        var cleaned = Clean(value);
        if (cleaned.Length == 0)
        {
            return cleaned;
        }

        var decomposed = cleaned.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
