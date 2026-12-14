using Werkwoorden.Content;

namespace Werkwoorden.Tests.Content;

public class UitlegTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    public static TheoryData<string> Sections => new()
    {
        "tijden", "kofschip", "hebben-of-zijn", "onregelmatige-werkwoorden", "scheidbare-werkwoorden", "modale-werkwoorden",
    };

    [Theory]
    [MemberData(nameof(Sections))]
    public void All_required_sections_exist_with_highlighted_examples(string slug)
    {
        var section = Store.FindUitleg(slug);

        Assert.NotNull(section);
        Assert.Contains("==", section.Markdown);
    }

    [Fact]
    public void Sections_are_ordered()
    {
        Assert.Equal("tijden", Store.Uitleg[0].Slug);
        Assert.Equal(Store.Uitleg.Select(s => s.Order).Order(), Store.Uitleg.Select(s => s.Order));
    }

    [Fact]
    public void Translation_is_returned_only_for_current_source_version()
    {
        Assert.NotNull(Store.FindUitlegTranslation("kofschip", "ru"));
        Assert.Null(Store.FindUitlegTranslation("kofschip", "xx"));
    }

    [Fact]
    public void Front_matter_is_parsed()
    {
        var (fields, body) = FrontMatter.Parse("---\ntitle: Test\nversion: 3\n---\n\nHallo\n", "t.md");

        Assert.Equal("Test", fields["title"]);
        Assert.Equal(3, FrontMatter.RequiredInt(fields, "version", "t.md"));
        Assert.Equal("Hallo\n", body);
    }

    [Fact]
    public void Missing_front_matter_names_the_file()
    {
        var ex = Assert.Throws<ContentException>(() => FrontMatter.Parse("Hallo", "uitleg/nl/x.md"));
        Assert.Contains("uitleg/nl/x.md", ex.Message);
    }
}
