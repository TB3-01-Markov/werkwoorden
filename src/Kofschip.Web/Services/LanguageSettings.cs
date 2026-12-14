using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Kofschip.Web.Services;

/// <summary>
/// Language choices of the visitor. The interface language selects UI strings; the translation
/// language selects verb translations and can differ from it. Filled per request from cookies
/// and carried into the interactive circuit as persistent state.
/// </summary>
public sealed class LanguageSettings
{
    /// <summary>Interface languages, in the order of the language switcher.</summary>
    public static readonly IReadOnlyList<string> InterfaceLanguages = ["nl", "en", "fr", "de", "es", "ru", "uk"];

    public const string DefaultInterfaceLanguage = "en";

    [PersistentState]
    public string InterfaceLanguage { get; set; } = DefaultInterfaceLanguage;

    [PersistentState]
    public string TranslationLanguage { get; set; } = "en";

    public static string NativeName(string language) => language switch
    {
        "nl" => "Nederlands",
        "en" => "English",
        "fr" => "Français",
        "de" => "Deutsch",
        "es" => "Español",
        "ru" => "Русский",
        "uk" => "Українська",
        _ => CultureInfo.GetCultureInfo(language).NativeName,
    };
}
