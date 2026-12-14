using Werkwoorden.Domain.Grammar;

namespace Werkwoorden.Tests.Domain;

public class KofschipRuleTests
{
    [Theory]
    [InlineData("werken", "te")]
    [InlineData("wonen", "de")]
    [InlineData("verhuizen", "de")]
    [InlineData("leven", "de")]
    [InlineData("fietsen", "te")]
    [InlineData("douchen", "te")]
    [InlineData("praten", "te")]
    [InlineData("antwoorden", "de")]
    public void Chooses_te_or_de_from_the_infinitive(string infinitive, string expected)
    {
        Assert.Equal(expected, KofschipRule.PastSuffix(infinitive));
    }

    [Theory]
    [InlineData("werken", null, "werkte", "gewerkt")]
    [InlineData("wonen", null, "woonde", "gewoond")]
    [InlineData("verhuizen", "ver", "verhuisde", "verhuisd")]
    [InlineData("leven", null, "leefde", "geleefd")]
    [InlineData("zetten", null, "zette", "gezet")]
    [InlineData("praten", null, "praatte", "gepraat")]
    [InlineData("betalen", "be", "betaalde", "betaald")]
    [InlineData("bellen", null, "belde", "gebeld")]
    [InlineData("geloven", "ge", "geloofde", "geloofd")]
    [InlineData("wandelen", null, "wandelde", "gewandeld")]
    [InlineData("eindigen", null, "eindigde", "geëindigd")]
    public void Builds_regular_forms(string infinitive, string? prefix, string past, string participle)
    {
        var verb = TestVerbs.Werken with { Id = infinitive, InseparablePrefix = prefix };

        var forms = KofschipRule.RegularForms(verb);

        Assert.Equal(past, forms.Singular);
        Assert.Equal(past + "n", forms.Plural);
        Assert.Equal(participle, forms.Participle);
    }

    /// <summary>Review B-08: typical mistakes a learner could really write, not nonsense forms.</summary>
    [Theory]
    [InlineData("gaan", null, "gade", "gegaad")]
    [InlineData("doen", null, "doede", "gedoed")]
    [InlineData("zien", null, "ziede", "gezied")]
    [InlineData("komen", null, "komde", "gekomd")]
    [InlineData("geven", null, "geefde", "gegeefd")]
    [InlineData("vergeten", "ver", "vergeette", "vergeet")]
    [InlineData("bewegen", "be", "beweegde", "beweegd")]
    [InlineData("ontslaan", "ont", "ontslade", "ontslaad")]
    public void Regularized_strong_verbs_look_like_real_mistakes(string infinitive, string? prefix, string past, string participle)
    {
        var verb = TestVerbs.Lopen with { Id = infinitive, InseparablePrefix = prefix };

        var forms = KofschipRule.RegularForms(verb);

        Assert.Equal(past, forms.Singular);
        Assert.Equal(participle, forms.Participle);
    }

    [Fact]
    public void Regularized_strong_verb_gives_the_typical_mistake()
    {
        Assert.Equal("loopte", KofschipRule.RegularForms(TestVerbs.Lopen).Singular);
        Assert.Equal("geloopt", KofschipRule.RegularForms(TestVerbs.Lopen).Participle);
    }

    [Fact]
    public void Separable_verb_keeps_its_prefix()
    {
        Assert.Equal("opgebeld", KofschipRule.RegularForms(TestVerbs.Opbellen).Participle);
    }
}
