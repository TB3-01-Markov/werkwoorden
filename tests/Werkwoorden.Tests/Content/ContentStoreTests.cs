using Werkwoorden.Content;

namespace Werkwoorden.Tests.Content;

public class ContentStoreTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    [Fact]
    public void Real_content_loads()
    {
        Assert.True(Store.Verbs.Count >= 150);
        Assert.True(Store.Themes.Count >= 22);
    }

    [Fact]
    public void Verbs_are_ordered_by_frequency()
    {
        var ranks = Store.Verbs.Select(v => v.FrequencyRank).ToList();
        Assert.Equal(ranks.Order(), ranks);
    }

    [Fact]
    public void Lopen_has_expected_forms()
    {
        var lopen = Store.FindVerb("lopen");

        Assert.NotNull(lopen);
        Assert.Equal("liep", lopen.ImperfectSingular);
        Assert.Equal("liepen", lopen.ImperfectPlural);
        Assert.Equal("gelopen", lopen.Participle);
        Assert.True(lopen.UsesHebben && lopen.UsesZijn);
    }

    [Theory]
    [InlineData("en", "to walk")]
    [InlineData("ru", "идти, ходить")]
    [InlineData("xx", "to walk")]
    public void Translation_falls_back_to_english(string language, string expected)
    {
        Assert.Equal(expected, Store.Translation("lopen", language));
    }

    [Fact]
    public void Verbs_of_a_theme_match_the_theme_filter()
    {
        var store = ContentStore.Load();
        foreach (var theme in store.Themes)
        {
            Assert.Equal(
                Werkwoorden.Domain.Exercises.VerbSetPicker.Candidates(store.Verbs, Werkwoorden.Domain.Exercises.VerbSetRequest.ForTheme(theme.Id)),
                store.VerbsOfTheme(theme.Id));
        }
    }
}
