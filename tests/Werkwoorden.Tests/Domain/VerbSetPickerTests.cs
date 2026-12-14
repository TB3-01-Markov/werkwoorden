using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests.Domain;

public class VerbSetPickerTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    [Fact]
    public void Theme_with_up_to_20_verbs_is_used_whole()
    {
        var set = VerbSetPicker.Pick(Store.Verbs, VerbSetRequest.ForTheme("dagritme"), new Random(1));

        Assert.Equal(8, set.Verbs.Count);
        Assert.All(set.Verbs, v => Assert.Contains("dagritme", v.Themes));
        Assert.False(set.TooFew);
    }

    [Fact]
    public void Theme_with_more_than_20_verbs_gives_20_random_verbs_from_it()
    {
        var many = Enumerable.Range(1, 30).Select(i => TestVerbs.Werken with { Id = $"v{i}", FrequencyRank = i }).ToList();

        var set = VerbSetPicker.Pick(many, VerbSetRequest.ForTheme("werk"), new Random(7));

        Assert.Equal(VerbSetPicker.MaxSetSize, set.Verbs.Count);
        Assert.Equal(30, set.Available);
        Assert.Equal(set.Verbs.Count, set.Verbs.Distinct().Count());
    }

    [Fact]
    public void Same_seed_gives_same_set()
    {
        var request = new VerbSetRequest { Random = true, Count = 10, Seed = 42 };

        var a = VerbSetPicker.Pick(Store.Verbs, request).Verbs.Select(v => v.Id);
        var b = VerbSetPicker.Pick(Store.Verbs, request).Verbs.Select(v => v.Id);

        Assert.Equal(a, b);
    }

    [Fact]
    public void Explicit_verb_list_is_kept()
    {
        var request = new VerbSetRequest { VerbIds = ["lopen", "gaan", "unknown"] };

        var set = VerbSetPicker.Pick(Store.Verbs, request, new Random(1));

        Assert.Equal(["lopen", "gaan"], set.Verbs.Select(v => v.Id));
    }

    [Fact]
    public void Every_theme_has_a_count_of_at_least_8()
    {
        Assert.All(Store.Themes, t =>
            Assert.True(VerbSetPicker.Candidates(Store.Verbs, VerbSetRequest.ForTheme(t.Id)).Count >= 8, t.Id));
    }

    [Fact]
    public void Request_round_trips_through_query_string()
    {
        var request = new VerbSetRequest
        {
            Random = true, Count = 20, IrregularOnly = true, Seed = 5,
            Filter = new VerbFilter { Level = Level.A2, Auxiliary = Auxiliary.Zijn },
        };

        var query = request.ToQueryString();
        var parsed = VerbSetRequest.Parse(Werkwoorden.Web.Services.QueryReader.From("?" + query));

        Assert.Equal("set=willekeurig&n=20&hulp=zijn&niveau=A2&onregelmatig=1&seed=5", query);
        Assert.Equal(request.ToQueryString(), parsed.ToQueryString());
    }
}
