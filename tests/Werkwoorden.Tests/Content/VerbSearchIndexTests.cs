using Werkwoorden.Content;
using Werkwoorden.Domain.Text;

namespace Werkwoorden.Tests.Content;

public class VerbSearchIndexTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    [Theory]
    [InlineData("liep")]
    [InlineData("liepen")]
    [InlineData("gelopen")]
    [InlineData("LIEP")]
    [InlineData("  liep ")]
    [InlineData("идти")]
    [InlineData("to walk")]
    public void Any_form_or_translation_finds_lopen(string query)
    {
        Assert.Contains(Store.SearchIndex.Search(query), v => v.Id == "lopen");
    }

    [Fact]
    public void Exact_form_comes_first()
    {
        Assert.Equal("lopen", Store.SearchIndex.Search("liep")[0].Id);
    }

    [Fact]
    public void Trema_is_ignored()
    {
        Assert.Equal("eindigen", Store.SearchIndex.Search("geeindigd")[0].Id);
        Assert.Equal("eindigen", Store.SearchIndex.Search("geëindigd")[0].Id);
    }

    [Fact]
    public void Separable_imperfect_with_prefix_finds_the_verb()
    {
        Assert.Equal("opbellen", Store.SearchIndex.Search("belde op")[0].Id);
    }

    [Fact]
    public void Unknown_word_finds_nothing()
    {
        Assert.Empty(Store.SearchIndex.Search("xyzzy"));
        Assert.Empty(Store.SearchIndex.Search("   "));
    }

    [Theory]
    [InlineData("Geëindigd", "geeindigd")]
    [InlineData("  Ik   ben ", "ik ben")]
    [InlineData("Ёлка", "елка")]
    public void Fold_removes_case_spaces_and_diacritics(string input, string expected)
    {
        Assert.Equal(expected, TextNormalizer.Fold(input));
    }
}
