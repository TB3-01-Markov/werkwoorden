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
    [InlineData("werken", "werkte", "gewerkt")]
    [InlineData("wonen", "woonde", "gewoond")]
    [InlineData("verhuizen", "verhuisde", "verhuisd")]
    [InlineData("leven", "leefde", "geleefd")]
    [InlineData("zetten", "zette", "gezet")]
    [InlineData("praten", "praatte", "gepraat")]
    [InlineData("betalen", "betaalde", "betaald")]
    [InlineData("bellen", "belde", "gebeld")]
    [InlineData("geloven", "geloofde", "geloofd")]
    [InlineData("wandelen", "wandelde", "gewandeld")]
    [InlineData("eindigen", "eindigde", "geëindigd")]
    public void Builds_regular_forms(string infinitive, string past, string participle)
    {
        var verb = TestVerbs.Werken with { Id = infinitive };

        var forms = KofschipRule.RegularForms(verb);

        Assert.Equal(past, forms.Singular);
        Assert.Equal(past + "n", forms.Plural);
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
