using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Tests.Components;

namespace Werkwoorden.Tests.Content;

public class ContentValidatorTests
{
    private static readonly ContentStore Real = ContentStore.Load();

    /// <summary>The real content files must be valid: a mistake in JSON makes the build red.</summary>
    [Fact]
    public void Real_content_is_valid()
    {
        var errors = ContentValidator.Validate(Real, KaartenPictureTests.FindIconDirectory());

        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    private static ContentStore With(Func<ContentData, ContentData> change) => new(change(Real.Data));

    [Fact]
    public void Missing_form_and_translation_are_reported_with_file_and_id()
    {
        var broken = With(d => d with
        {
            Verbs = d.Verbs.Select(v => v.Id == "lopen" ? v with { Participle = "" } : v).ToList(),
            Translations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["en"] = new Dictionary<string, string>() },
        });

        var errors = ContentValidator.Validate(broken);

        Assert.Contains(errors, e => e.StartsWith("verbs.json: 'lopen': a form is missing", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.StartsWith("translations/ru.json: 'lopen': translation is missing", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_icon_file_is_reported()
    {
        var errors = ContentValidator.Validate(Real, Path.GetTempPath());

        Assert.Contains(errors, e => e.Contains("icon file '1F6B6.svg' does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public void Answer_that_does_not_match_the_reference_is_reported()
    {
        var bad = new Sentence
        {
            Id = "s-bad", VerbId = "lopen", Tense = Tense.Imperfectum, Subject = new Subject(Person.Ik),
            Text = "Ik {0} naar huis.", Answers = [["loopte"]],
        };
        var store = Rebuild(sentences: [.. Real.Sentences, bad], sources: new Dictionary<string, string> { ["s-bad"] = "sentences/beweging.json" });

        var errors = ContentValidator.Validate(store);

        Assert.Contains(errors, e => e.StartsWith("sentences/beweging.json: 's-bad': answer 'loopte' does not match", StringComparison.Ordinal));
    }

    [Fact]
    public void Inverted_jij_must_use_the_form_without_t()
    {
        var bad = new Sentence
        {
            Id = "s-jij", VerbId = "gaan", Tense = Tense.Perfectum, Subject = new Subject(Person.Jij, Inverted: true),
            Text = "Gisteren {0} jij naar huis {1}.", Answers = [["bent"], ["gegaan"]],
        };

        var errors = ContentValidator.Validate(Rebuild(sentences: [.. Real.Sentences, bad]));

        Assert.Contains(errors, e => e.Contains("'s-jij': answer 'bent'", StringComparison.Ordinal));
    }

    [Fact]
    public void Field_count_must_match_the_answers()
    {
        var bad = new Sentence
        {
            Id = "s-fields", VerbId = "lopen", Tense = Tense.Imperfectum, Subject = new Subject(Person.Ik),
            Text = "Ik {0} naar {1}.", Answers = [["liep"]],
        };

        Assert.Contains(ContentValidator.Validate(Rebuild(sentences: [.. Real.Sentences, bad])), e => e.Contains("'s-fields'", StringComparison.Ordinal));
    }

    [Fact]
    public void Theme_with_fewer_than_8_verbs_is_reported()
    {
        var store = With(d => d with
        {
            Verbs = d.Verbs.Select(v => v.Themes.Contains("dagritme") && v.Id == "slapen" ? v with { Themes = ["lichaam"] } : v).ToList(),
        });

        Assert.Contains(ContentValidator.Validate(store), e => e == "themes.json: 'dagritme': only 7 verbs, at least 8 are needed.");
    }

    [Fact]
    public void Theory_translation_made_from_an_old_version_is_reported()
    {
        var store = Rebuild(uitleg: Real.Uitleg.Select(s => s.Slug == "kofschip" ? s with { Version = 2 } : s).ToList());

        var errors = ContentValidator.Validate(store);

        Assert.Contains(errors, e => e.StartsWith("uitleg/ru/kofschip.md: 'kofschip': made from Dutch version 1, current version is 2", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_theory_translation_is_reported()
    {
        var store = Rebuild(translations: Real.UitlegTranslations.Where(t => !(t.Language == "uk" && t.Slug == "tijden")).ToList());

        Assert.Contains(ContentValidator.Validate(store), e => e.StartsWith("uitleg/uk/tijden.md: 'tijden': translation is missing", StringComparison.Ordinal));
    }

    [Fact]
    public void Duplicate_ids_are_reported_also_with_other_case()
    {
        var lopen = Real.FindVerb("lopen")!;
        var store = With(d => d with { Verbs = [.. d.Verbs, lopen with { Id = "Lopen" }] });

        var errors = ContentValidator.Validate(store);

        Assert.Contains("verbs.json: 'lopen': id is used 2 times.", errors);
        Assert.Same(lopen, store.FindVerb("LOPEN"));
    }

    [Theory]
    [InlineData("## Kop {onclick=alert(1)}", "attribute block {onclick=alert(1)} is not allowed")]
    [InlineData("## Kop {#ok .rood}", "attribute block {#ok .rood} is not allowed")]
    [InlineData("[klik](javascript:alert(1))", "link 'javascript:alert(1' is not allowed")]
    [InlineData("[klik](//evil.example)", "link '//evil.example' is not allowed")]
    [InlineData("<javascript:alert(1)>", "automatic link <javascript:alert(1)> is not allowed")]
    public void Unsafe_markdown_is_reported(string markdown, string message)
    {
        var store = Rebuild(uitleg: Real.Uitleg.Select(s => s.Slug == "kofschip" ? s with { Markdown = s.Markdown + "\n\n" + markdown } : s).ToList());

        var errors = ContentValidator.Validate(store);

        Assert.Contains(errors, e => e.StartsWith("uitleg/nl/kofschip.md: 'kofschip': ", StringComparison.Ordinal) && e.Contains(message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/uitleg/tijden#perfectum")]
    [InlineData("#zijn")]
    [InlineData("https://nl.wikipedia.org/wiki/Werkwoord")]
    public void Safe_links_are_allowed(string url) => Assert.True(ContentValidator.IsSafeLink(url));

    [Theory]
    [InlineData("perfectum", true)]
    [InlineData("Perfectum", true)]
    [InlineData("2", false)]
    [InlineData("-1", false)]
    [InlineData("perfectum, imperfectum", false)]
    [InlineData("", false)]
    public void Enum_values_in_content_must_be_names(string value, bool valid)
    {
        if (valid)
        {
            Assert.Equal(Tense.Perfectum, ContentLoader.ParseEnum<Tense>(value, "verbs.json: 'x'", "tense"));
        }
        else
        {
            var ex = Assert.Throws<ContentException>(() => ContentLoader.ParseEnum<Tense>(value, "verbs.json: 'x'", "tense"));
            Assert.Equal($"verbs.json: 'x': invalid tense '{value}'.", ex.Message);
        }
    }

    [Fact]
    public void An_empty_file_is_named_once()
    {
        var directory = Directory.CreateTempSubdirectory("werkwoorden-test-").FullName;
        File.WriteAllText(Path.Combine(directory, "verbs.json"), "null");

        var ex = Assert.Throws<ContentException>(() => ContentLoader.ReadJson<List<object>>(directory, "verbs.json"));

        Assert.Equal("verbs.json: file is empty.", ex.Message);
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public void Prefix_data_is_checked()
    {
        var store = With(d => d with
        {
            Verbs = d.Verbs.Select(v => v.Id switch
            {
                "betalen" => v with { InseparablePrefix = null },
                "geven" => v with { InseparablePrefix = "ge" },
                "vertellen" => v with { InseparablePrefix = "vert" },
                _ => v,
            }).ToList(),
        });

        var errors = ContentValidator.Validate(store);

        Assert.Contains(errors, e => e.StartsWith("verbs.json: 'betalen': the participle 'betaald' has no ge-", StringComparison.Ordinal));
        Assert.DoesNotContain(errors, e => e.StartsWith("verbs.json: 'geven'", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.StartsWith("verbs.json: 'vertellen': unknown prefix 'vert'", StringComparison.Ordinal));
    }

    private static ContentStore Rebuild(
        IReadOnlyList<Sentence>? sentences = null,
        IReadOnlyDictionary<string, string>? sources = null,
        IReadOnlyList<UitlegSection>? uitleg = null,
        IReadOnlyList<UitlegTranslation>? translations = null) =>
        With(d => d with
        {
            Sentences = sentences ?? d.Sentences,
            SourceFiles = sources ?? d.SourceFiles,
            Uitleg = uitleg ?? d.Uitleg,
            UitlegTranslations = translations ?? d.UitlegTranslations,
        });
}
