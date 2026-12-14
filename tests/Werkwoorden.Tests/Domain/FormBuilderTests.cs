using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests.Domain;

public class FormBuilderTests
{
    [Theory]
    [InlineData(Person.Ik, "liep")]
    [InlineData(Person.Jij, "liep")]
    [InlineData(Person.U, "liep")]
    [InlineData(Person.Hij, "liep")]
    [InlineData(Person.Wij, "liepen")]
    [InlineData(Person.Jullie, "liepen")]
    [InlineData(Person.ZijPlural, "liepen")]
    public void Imperfectum_uses_singular_or_plural(Person person, string expected)
    {
        var phrase = FormBuilder.Build(TestVerbs.Lopen, Tense.Imperfectum, new Subject(person));

        Assert.Null(phrase.Auxiliary);
        Assert.Equal(expected, Assert.Single(phrase.Parts).Main);
    }

    [Theory]
    [InlineData(Person.Ik, false, "ben")]
    [InlineData(Person.Jij, false, "bent")]
    [InlineData(Person.Jij, true, "ben")]
    [InlineData(Person.U, false, "bent")]
    [InlineData(Person.Hij, false, "is")]
    [InlineData(Person.Het, false, "is")]
    [InlineData(Person.Wij, false, "zijn")]
    [InlineData(Person.ZijPlural, false, "zijn")]
    public void Perfectum_with_zijn_for_all_persons(Person person, bool inverted, string aux)
    {
        var phrase = FormBuilder.Build(TestVerbs.Gaan, Tense.Perfectum, new Subject(person, inverted));

        Assert.Equal(Auxiliary.Zijn, phrase.Auxiliary);
        Assert.Equal(aux, phrase.Parts[0].Main);
        Assert.Equal("gegaan", phrase.Parts[1].Main);
    }

    [Theory]
    [InlineData(Person.Ik, false, "heb")]
    [InlineData(Person.Jij, false, "hebt")]
    [InlineData(Person.Jij, true, "heb")]
    [InlineData(Person.Hij, false, "heeft")]
    [InlineData(Person.Men, false, "heeft")]
    [InlineData(Person.Jullie, false, "hebben")]
    public void Perfectum_with_hebben_for_all_persons(Person person, bool inverted, string aux)
    {
        var phrase = FormBuilder.Build(TestVerbs.Werken, Tense.Perfectum, new Subject(person, inverted));

        Assert.Equal(aux, phrase.Parts[0].Main);
        Assert.Equal("gewerkt", phrase.Parts[1].Main);
    }

    [Fact]
    public void U_accepts_both_hebt_and_heeft()
    {
        var phrase = FormBuilder.Build(TestVerbs.Werken, Tense.Perfectum, new Subject(Person.U));

        Assert.True(phrase.Parts[0].Accepts("hebt"));
        Assert.True(phrase.Parts[0].Accepts("heeft"));
    }

    [Fact]
    public void Jij_after_the_verb_loses_the_t()
    {
        var normal = FormBuilder.AuxiliaryForm(Auxiliary.Zijn, Tense.Perfectum, new Subject(Person.Jij));
        var inverted = FormBuilder.AuxiliaryForm(Auxiliary.Zijn, Tense.Perfectum, new Subject(Person.Jij, Inverted: true));

        Assert.Equal("bent", normal.Main);
        Assert.Equal("ben", inverted.Main);
    }

    [Theory]
    [InlineData(Person.Ik, "had", "was")]
    [InlineData(Person.Wij, "hadden", "waren")]
    public void Plusquamperfectum_uses_past_of_auxiliary(Person person, string hebben, string zijn)
    {
        var subject = new Subject(person);
        var phrases = FormBuilder.BuildAll(TestVerbs.Lopen, Tense.Plusquamperfectum, subject);

        Assert.Equal(2, phrases.Count);
        Assert.Equal([hebben, "gelopen"], phrases[0].Parts.Select(p => p.Main));
        Assert.Equal([zijn, "gelopen"], phrases[1].Parts.Select(p => p.Main));
    }

    [Fact]
    public void Separable_verb_splits_in_imperfectum()
    {
        var phrase = FormBuilder.Build(TestVerbs.Opbellen, Tense.Imperfectum, new Subject(Person.Hij));

        Assert.Equal(["belde", "op"], phrase.Parts.Select(p => p.Main));
        Assert.Equal("belde … op", phrase.ReferenceDisplay);
    }

    [Fact]
    public void Separable_verb_keeps_prefix_in_participle()
    {
        var phrase = FormBuilder.Build(TestVerbs.Opbellen, Tense.Perfectum, new Subject(Person.Hij));

        Assert.Equal("heeft opgebeld", phrase.Display);
    }

    [Fact]
    public void Modal_verb_with_infinitive_uses_double_infinitive()
    {
        var phrase = FormBuilder.BuildDoubleInfinitive(TestVerbs.Moeten, Tense.Perfectum, new Subject(Person.Ik));

        Assert.Equal("heb moeten", phrase.Display);
    }

    [Fact]
    public void Wrong_auxiliary_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            FormBuilder.Build(TestVerbs.Gaan, Tense.Perfectum, new Subject(Person.Ik), Auxiliary.Hebben));
    }

    [Theory]
    [InlineData("ik", Person.Ik)]
    [InlineData("we", Person.Wij)]
    [InlineData("zij-mv", Person.ZijPlural)]
    [InlineData(" Jullie ", Person.Jullie)]
    public void Subject_codes_are_parsed(string code, Person expected)
    {
        Assert.Equal(expected, Subject.ParsePerson(code));
    }
}
