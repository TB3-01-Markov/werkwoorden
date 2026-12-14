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

    private static ContentStore With(Func<ContentStore, ContentStore> change) => change(Real);

    [Fact]
    public void Missing_form_and_translation_are_reported_with_file_and_id()
    {
        var broken = With(c => new ContentStore(c.DataDirectory,
            c.Verbs.Select(v => v.Id == "lopen" ? v with { Participle = "" } : v).ToList(), c.Themes,
            new Dictionary<string, IReadOnlyDictionary<string, string>> { ["en"] = new Dictionary<string, string>() })
        {
            Uitleg = c.Uitleg, UitlegTranslations = c.UitlegTranslations, Feedback = c.Feedback,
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
        var store = new ContentStore(Real.DataDirectory,
            Real.Verbs.Select(v => v.Themes.Contains("dagritme") && v.Id == "slapen" ? v with { Themes = ["lichaam"] } : v).ToList(),
            Real.Themes, TranslationsOf(Real))
        { Uitleg = Real.Uitleg, UitlegTranslations = Real.UitlegTranslations, Feedback = Real.Feedback };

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

    private static Dictionary<string, IReadOnlyDictionary<string, string>> TranslationsOf(ContentStore c) =>
        ContentStore.TranslationLanguages.ToDictionary(
            l => l,
            l => (IReadOnlyDictionary<string, string>)c.Verbs.ToDictionary(v => v.Id, v => c.Translation(v.Id, l)));

    private static ContentStore Rebuild(
        IReadOnlyList<Sentence>? sentences = null,
        IReadOnlyDictionary<string, string>? sources = null,
        IReadOnlyList<UitlegSection>? uitleg = null,
        IReadOnlyList<UitlegTranslation>? translations = null) =>
        new(Real.DataDirectory, Real.Verbs, Real.Themes, TranslationsOf(Real))
        {
            Sentences = sentences ?? Real.Sentences,
            Texts = Real.Texts,
            SourceFiles = sources ?? Real.SourceFiles,
            Uitleg = uitleg ?? Real.Uitleg,
            UitlegTranslations = translations ?? Real.UitlegTranslations,
            Feedback = Real.Feedback,
        };
}
