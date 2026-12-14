using Werkwoorden.Content;
using Werkwoorden.Domain.Common;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests.Domain;

public class GeneratorTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    private static ExerciseContext Context(string theme, int seed)
    {
        var request = VerbSetRequest.ForTheme(theme).WithSeed(seed);
        var set = VerbSetPicker.Pick(Store.Verbs, request);
        return new ExerciseContext(request, set.Verbs, Store.Sentences, Store.Texts, new Random(seed));
    }

    [Fact]
    public void Every_mode_has_a_generator_with_its_progress_name()
    {
        Assert.Equal("kaarten", new KaartenGenerator().Mode);
        Assert.Equal("kiezen", new KiezenGenerator().Mode);
        Assert.Equal("invullen", new InvullenGenerator().Mode);
    }

    [Fact]
    public void Generators_build_tasks_from_the_context()
    {
        Assert.Equal(8, new KaartenGenerator().Generate(Context("dagritme", 1)).Count);
        Assert.Equal(KiezenGenerator.SeriesLength, new KiezenGenerator().Generate(Context("beweging", 1)).Count);
        Assert.Equal("t-eten-1", Assert.Single(new InvullenGenerator().Generate(Context("eten", 1))).Id);
    }

    [Fact]
    public void Same_seed_gives_the_same_shuffle()
    {
        var a = Enumerable.Range(0, 20).Shuffled(new Random(5));
        var b = Enumerable.Range(0, 20).Shuffled(new Random(5));

        Assert.Equal(a, b);
        Assert.Equal(Enumerable.Range(0, 20), a.Order());
    }

    [Theory]
    [InlineData("onregelmatig", VerbKind.Irregular)]
    [InlineData("GEMENGD", VerbKind.Mixed)]
    [InlineData("x", null)]
    [InlineData(null, null)]
    public void Kind_is_parsed(string? value, VerbKind? expected) => Assert.Equal(expected, VerbFilter.ParseKind(value));

    [Theory]
    [InlineData("A2", Level.A2)]
    [InlineData("C2", null)]
    [InlineData("7", null)]
    public void Level_is_parsed(string value, Level? expected) => Assert.Equal(expected, VerbFilter.ParseLevel(value));

    [Theory]
    [InlineData("100", 100)]
    [InlineData("73", null)]
    public void Top_is_parsed(string value, int? expected) => Assert.Equal(expected, VerbFilter.ParseTop(value));
}
