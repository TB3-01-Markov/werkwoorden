using System.Globalization;
using System.Xml.Linq;
using Bunit;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Components.Shared;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class LocalizationTests : BunitContext
{
    public LocalizationTests()
    {
        this.AddWerkwoorden("/kiezen");
    }

    private static string ResourceDirectory() =>
        Path.Combine(Path.GetDirectoryName(KaartenPictureTests.FindIconDirectory())!, "..", "Resources");

    private static HashSet<string> Keys(string file) =>
        XDocument.Load(file).Root!.Elements("data").Select(d => d.Attribute("name")!.Value).ToHashSet();

    [Fact]
    public void Every_interface_language_has_every_string()
    {
        var neutral = Keys(Path.Combine(ResourceDirectory(), "SharedResource.resx"));
        Assert.True(neutral.Count > 100);

        foreach (var language in LanguageSettings.InterfaceLanguages.Where(l => l != "en"))
        {
            var file = Path.Combine(ResourceDirectory(), $"SharedResource.{language}.resx");
            Assert.True(File.Exists(file), file);
            Assert.Equal(neutral.Order(), Keys(file).Order());
        }
    }

    /// <summary>tools/i18n/strings.json is the source; run tools/i18n/gen-resx.py after editing it.</summary>
    [Fact]
    public void Resx_files_match_the_string_table()
    {
        var table = System.Text.Json.JsonDocument.Parse(File.ReadAllText(
            Path.Combine(ResourceDirectory(), "..", "..", "..", "tools", "i18n", "strings.json"))).RootElement;

        foreach (var language in LanguageSettings.InterfaceLanguages)
        {
            var file = Path.Combine(ResourceDirectory(), language == "en" ? "SharedResource.resx" : $"SharedResource.{language}.resx");
            var values = XDocument.Load(file).Root!.Elements("data")
                .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value);
            var expected = table.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetProperty(language).GetString());

            Assert.True(expected.Count == values.Count && expected.All(kv => values.GetValueOrDefault(kv.Key) == kv.Value),
                $"{Path.GetFileName(file)} differs from tools/i18n/strings.json — run: python3 tools/i18n/gen-resx.py");
        }
    }

    private static System.Text.Json.JsonElement StringTable() =>
        System.Text.Json.JsonDocument.Parse(File.ReadAllText(
            Path.Combine(ResourceDirectory(), "..", "..", "..", "tools", "i18n", "strings.json"))).RootElement;

    /// <summary>Every text has exactly the site's languages (Werkwoorden.Domain.Languages).</summary>
    [Fact]
    public void String_table_has_the_sites_languages()
    {
        foreach (var entry in StringTable().EnumerateObject())
        {
            Assert.Equal(
                Werkwoorden.Domain.Languages.Interface.Order(),
                entry.Value.EnumerateObject().Select(p => p.Name).Order());
        }
    }

    /// <summary>
    /// The same {0}, {1} … in every language, and no stray brace: a "{" in a translation would throw a
    /// FormatException and break the page (second review).
    /// </summary>
    [Fact]
    public void Placeholders_match_in_every_language()
    {
        var problems = new List<string>();
        foreach (var entry in StringTable().EnumerateObject())
        {
            var english = Placeholders(entry.Value.GetProperty("en").GetString()!);
            foreach (var text in entry.Value.EnumerateObject())
            {
                var value = text.Value.GetString()!;
                if (!Placeholders(value).SetEquals(english))
                {
                    problems.Add($"{entry.Name} ({text.Name}): placeholders differ from English");
                }

                try
                {
                    _ = string.Format(CultureInfo.InvariantCulture, value, "a", "b", "c", "d", "e");
                }
                catch (FormatException)
                {
                    problems.Add($"{entry.Name} ({text.Name}): not a valid format string");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static HashSet<string> Placeholders(string text) =>
        System.Text.RegularExpressions.Regex.Matches(text, @"\{\d+[^}]*\}").Select(m => m.Value).ToHashSet();

    [Fact]
    public void No_string_is_left_empty()
    {
        foreach (var file in Directory.GetFiles(ResourceDirectory(), "SharedResource*.resx"))
        {
            Assert.All(XDocument.Load(file).Root!.Elements("data"), d =>
                Assert.False(string.IsNullOrWhiteSpace(d.Element("value")!.Value), $"{Path.GetFileName(file)}: {d.Attribute("name")!.Value}"));
        }
    }

    [Fact]
    public void Page_renders_in_the_chosen_language()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");
            var cut = Render<Oefenen>();
            Assert.Equal("Что учим?", cut.Find("h1").TextContent);

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("nl");
            Assert.Equal("Wat leren we?", Render<Oefenen>().Find("h1").TextContent);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Switcher_offers_all_seven_languages_and_returns_to_the_page()
    {
        var cut = Render<LanguageSwitcher>();

        var links = cut.FindAll(".lang-interface a");
        Assert.Equal(7, links.Count);
        Assert.Equal("/taal?lang=ru&terug=%2Fkiezen", links.Single(a => a.GetAttribute("lang") == "ru").GetAttribute("href"));
    }

    [Theory]
    [InlineData("/kiezen?thema=eten", "/kiezen?thema=eten")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("/\t/evil.example", "/")]
    [InlineData("/\r\n/evil.example", "/")]
    [InlineData("/werkwoorden?q=ge\u00EBindigd", "/")]
    [InlineData("/werkwoorden?q=ge%C3%ABindigd", "/werkwoorden?q=ge%C3%ABindigd")]
    [InlineData("/", "/")]
    [InlineData(null, "/")]
    public void Return_address_must_be_local(string? url, string expected)
    {
        Assert.Equal(expected, LanguageEndpoints.SafeReturnUrl(url));
    }
}

public class TranslationLanguageTests : BunitContext
{
    [Theory]
    [InlineData("ru", "ru")]
    [InlineData("fr", "fr")]
    [InlineData("nl", "en")]
    [InlineData("en", "en")]
    public void Default_translation_follows_the_interface_and_dutch_gets_english(string ui, string expected)
    {
        Assert.Equal(expected, LanguageSettings.DefaultTranslationFor(ui));
    }

    [Fact]
    public void Cards_use_the_translation_language_not_the_interface_language()
    {
        this.AddWerkwoorden("/kaarten?thema=basis");
        var settings = Services.GetRequiredService<LanguageSettings>();
        settings.InterfaceLanguage = "en";
        settings.TranslationLanguage = "uk";

        var cut = Render<Kaarten>();
        cut.FindAll(".side-switch button")[1].Click();

        Assert.Contains(cut.FindAll(".form-small"), s => s.TextContent == "бути");
    }

    [Fact]
    public void Switcher_lists_translation_languages_and_automatic()
    {
        this.AddWerkwoorden("/werkwoorden");

        var cut = Render<LanguageSwitcher>();

        var links = cut.FindAll(".lang-translation a");
        Assert.Equal(7, links.Count);
        Assert.Equal("/vertaling?lang=auto&terug=%2Fwerkwoorden", links[0].GetAttribute("href"));
        Assert.Equal("true", links[0].GetAttribute("aria-current"));
    }
}
