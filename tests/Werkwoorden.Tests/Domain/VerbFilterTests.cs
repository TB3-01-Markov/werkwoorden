using Werkwoorden.Content;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests.Domain;

public class VerbFilterTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    [Fact]
    public void Empty_filter_keeps_all_verbs()
    {
        Assert.Equal(Store.Verbs.Count, new VerbFilter().Apply(Store.Verbs).Count);
    }

    [Fact]
    public void Filters_combine()
    {
        var filter = new VerbFilter { Theme = "beweging", Auxiliary = Auxiliary.Zijn, Kind = VerbKind.Irregular };

        var result = filter.Apply(Store.Verbs);

        Assert.NotEmpty(result);
        Assert.All(result, v =>
        {
            Assert.Contains("beweging", v.Themes);
            Assert.True(v.UsesZijn);
            Assert.Equal(VerbType.Strong, v.Type);
        });
        Assert.Contains(result, v => v.Id == "gaan");
        Assert.DoesNotContain(result, v => v.Id == "fietsen");
    }

    [Fact]
    public void Level_means_up_to_that_level()
    {
        var result = new VerbFilter { Level = Level.A1 }.Apply(Store.Verbs);

        Assert.All(result, v => Assert.Equal(Level.A1, v.Level));
    }

    [Fact]
    public void Top_and_separable()
    {
        Assert.All(new VerbFilter { Top = 50 }.Apply(Store.Verbs), v => Assert.True(v.FrequencyRank <= 50));
        Assert.All(new VerbFilter { SeparableOnly = true }.Apply(Store.Verbs), v => Assert.True(v.IsSeparable));
    }

    [Fact]
    public void Filter_round_trips_through_query_string()
    {
        var filter = new VerbFilter
        {
            Theme = "beweging", Kind = VerbKind.Mixed, Auxiliary = Auxiliary.Hebben,
            SeparableOnly = true, Level = Level.A2, Top = 100,
        };

        var query = filter.ToQuery().ToDictionary(p => p.Key, p => p.Value);
        var parsed = VerbFilter.Parse(query.GetValueOrDefault);

        Assert.Equal(filter, parsed);
        Assert.Equal("thema=beweging&type=gemengd&hulp=hebben&scheidbaar=1&niveau=A2&top=100", filter.ToQueryString());
    }

    [Fact]
    public void Invalid_query_values_are_ignored()
    {
        var parsed = VerbFilter.Parse(key => key switch { "top" => "73", "niveau" => "C2", "hulp" => "x", _ => null });

        Assert.True(parsed.IsEmpty);
    }

    [Theory]
    [InlineData("A1", true)]
    [InlineData("b1", true)]
    [InlineData("1", false)]
    [InlineData("A1,B1", false)]
    [InlineData("C2", false)]
    public void Level_in_the_address_must_be_a_name(string value, bool valid) =>
        Assert.Equal(valid, VerbFilter.ParseLevel(value) is not null);
}
