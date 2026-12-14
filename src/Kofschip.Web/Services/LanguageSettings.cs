namespace Kofschip.Web.Services;

/// <summary>
/// Per-request language choices. The interface language selects UI strings;
/// the translation language selects verb translations and can differ from it.
/// </summary>
public sealed class LanguageSettings
{
    public string InterfaceLanguage { get; set; } = "en";

    public string TranslationLanguage { get; set; } = "en";
}
