namespace Werkwoorden.Domain;

/// <summary>
/// The site's languages, in one place: Dutch is what is learned; the others are interface and translation
/// languages. Adding a language starts here (then strings.json, translations and theory texts; the tests list
/// what is missing).
/// </summary>
public static class Languages
{
    public const string Dutch = "nl";

    /// <summary>Languages of verb translations, theory texts and "Why?" explanations.</summary>
    public static readonly IReadOnlyList<string> Translation = ["en", "fr", "de", "es", "ru", "uk"];

    /// <summary>Interface languages: Dutch plus the translation languages.</summary>
    public static readonly IReadOnlyList<string> Interface = [Dutch, .. Translation];
}
