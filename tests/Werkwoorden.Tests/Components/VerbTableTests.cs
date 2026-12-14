using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class VerbTableTests : BunitContext
{
    private readonly ContentStore _store = ContentStore.Load();

    public VerbTableTests()
    {
        Services.AddLocalization(o => o.ResourcesPath = "Resources");
        Services.AddSingleton(_store);
    }

    [Fact]
    public void Shows_all_columns_for_a_verb()
    {
        var lopen = _store.FindVerb("lopen")!;

        var cut = Render<VerbTable>(p => p.Add(t => t.Verbs, [lopen]));

        var cells = cut.FindAll("tbody td").Select(td => td.TextContent.Trim()).ToList();
        Assert.Equal("to walk", cells[0]);
        Assert.Equal("liep", cells[1]);
        Assert.Equal("liepen", cells[2]);
        Assert.Contains("heeft gelopen", cells[3]);
        Assert.Contains("is gelopen", cells[3]);
        Assert.Contains("had gelopen", cells[4]);
        Assert.Contains("was gelopen", cells[4]);
    }

    [Fact]
    public void Hebben_and_zijn_differ_by_class_and_icon()
    {
        var cut = Render<VerbTable>(p => p.Add(t => t.Verbs, [_store.FindVerb("lopen")!]));

        Assert.NotEmpty(cut.FindAll(".aux-hebben svg[aria-label=hebben]"));
        Assert.NotEmpty(cut.FindAll(".aux-zijn svg[aria-label=zijn]"));
    }

    [Fact]
    public void Separable_verb_shows_split_imperfectum()
    {
        var cut = Render<VerbTable>(p => p.Add(t => t.Verbs, [_store.FindVerb("opbellen")!]));

        Assert.Contains("belde … op", cut.Markup);
    }
}
