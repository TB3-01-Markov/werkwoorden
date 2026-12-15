using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;

namespace Werkwoorden.Tests.Domain;

public class DistractorBuilderTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    [Fact]
    public void Lopen_imperfectum_gets_typical_mistakes()
    {
        var options = DistractorBuilder.Distractors(TestVerbs.Lopen, Tense.Imperfectum, new Subject(Person.Ik), GapRole.Finite, ["liep"]);

        Assert.Equal(["loopte", "liepen", "gelopen"], options.Select(o => o.Text));
        Assert.Equal([ErrorType.Regularized, ErrorType.OtherNumber, ErrorType.ParticipleInsteadOfPast], options.Select(o => o.Error!.Value));
    }

    [Fact]
    public void Weak_verb_gets_te_de_swap()
    {
        var options = DistractorBuilder.Distractors(TestVerbs.Werken, Tense.Imperfectum, new Subject(Person.Ik), GapRole.Finite, ["werkte"]);

        Assert.Equal("werkde", options[0].Text);
        Assert.Equal(ErrorType.KofschipSwap, options[0].Error);
    }

    [Fact]
    public void Auxiliary_gap_offers_the_other_auxiliary()
    {
        var options = DistractorBuilder.Distractors(TestVerbs.Gaan, Tense.Perfectum, new Subject(Person.Hij), GapRole.Auxiliary, ["is"]);

        Assert.Contains(options, o => o.Text == "heeft" && o.Error == ErrorType.OtherAuxiliary);
    }

    [Fact]
    public void Rule_links_point_to_the_broken_rule()
    {
        Assert.Equal("onregelmatige-werkwoorden#geen-te-de", DistractorBuilder.RuleLink(ErrorType.Regularized, TestVerbs.Lopen));
        Assert.Equal("hebben-of-zijn", DistractorBuilder.RuleLink(ErrorType.OtherAuxiliary, TestVerbs.Gaan));
        Assert.Equal("kofschip#regel", DistractorBuilder.RuleLink(ErrorType.KofschipSwap, TestVerbs.Werken));
    }

    [Fact]
    public void Every_sentence_and_example_gets_three_different_wrong_options()
    {
        var items = Store.Sentences.Where(s => s.FieldCount == 1)
            .Concat(Store.Verbs.Select(Sentence.FromExample).OfType<Sentence>());

        Assert.All(items, s =>
        {
            var verb = Store.FindVerb(s.VerbId)!;
            var options = DistractorBuilder.Options(verb, s.Tense, s.Subject, s.Answers[0].ToList(), new Random(1));
            Assert.True(options.Count == 4, $"{s.Id}: {string.Join(", ", options.Select(o => o.Text))}");
            Assert.Single(options, o => o.IsCorrect);
            Assert.Equal(4, options.Select(o => o.Text.ToLowerInvariant()).Distinct().Count());
        });
    }

    [Fact]
    public void Series_has_10_questions_from_the_set()
    {
        var verbs = Store.Verbs.Where(v => v.Themes.Contains("beweging")).ToList();

        var questions = KiezenGenerator.Generate(verbs, Store.Sentences, new Random(3));

        Assert.Equal(10, questions.Count);
        Assert.All(questions, q => Assert.Contains(q.Verb, verbs));
        Assert.Equal(10, questions.Select(q => q.Sentence.Id).Distinct().Count());
    }

    [Fact]
    public void Example_sentence_becomes_a_gap()
    {
        var sentence = Sentence.FromExample(TestVerbs.Lopen)!;

        Assert.Equal("Gisteren {0} ik naar huis.", sentence.Text);
        Assert.Equal("liep", sentence.Answers[0][0]);
    }
}

public class CorrectAuxiliaryTests
{
    private static readonly ContentStore Store = ContentStore.Load();

    private static KiezenQuestion Question(string sentenceId)
    {
        var sentence = Store.Sentences.Single(s => s.Id == sentenceId);
        var verb = Store.FindVerb(sentence.VerbId)!;
        return new KiezenQuestion(sentence, verb, DistractorBuilder.Options(verb, sentence.Tense, sentence.Subject, sentence.Answers[0].ToList(), new Random(1)));
    }

    [Fact]
    public void Auxiliary_comes_from_the_sentence_not_from_spelling()
    {
        var rijden = Store.Sentences.First(s => s.VerbId == "rijden" && s.Answers[0][0] == "is");
        var question = Question(rijden.Id);

        Assert.Equal(Werkwoorden.Domain.Verbs.Auxiliary.Zijn, question.CorrectAuxiliary);
        var text = Store.Feedback.Explain(ErrorType.OtherAuxiliary, "nl", question.Verb, "heeft", question.Correct, question.CorrectAuxiliary);
        Assert.Contains("met zijn", text);
    }

    [Theory]
    [InlineData("rijden")]
    [InlineData("genezen")]
    [InlineData("veranderen")]
    public void Verbs_with_both_auxiliaries_never_call_a_form_of_zijn_the_wrong_auxiliary(string verbId)
    {
        foreach (var sentence in Store.Sentences.Where(s => s.VerbId == verbId && s.Tense != Tense.Imperfectum))
        {
            var verb = Store.FindVerb(verbId)!;
            var options = DistractorBuilder.Distractors(verb, sentence.Tense, sentence.Subject,
                DistractorBuilder.RoleOf(verb, sentence.Tense, sentence.Subject, sentence.Answers[0][0]), sentence.Answers[0]);

            // Both auxiliaries are right for this verb in some sentence: a wrong option can only be a wrong tense or number.
            Assert.DoesNotContain(options, o => o.Error == ErrorType.OtherAuxiliary);
        }
    }

    [Fact]
    public void Auxiliary_distractors_follow_the_auxiliary_of_the_answer()
    {
        var rijden = Store.Sentences.First(s => s.VerbId == "rijden" && s.Tense == Tense.Perfectum && s.Answers[0][0] == "is");
        var verb = Store.FindVerb("rijden")!;

        var options = DistractorBuilder.Distractors(verb, rijden.Tense, rijden.Subject, GapRole.Auxiliary, rijden.Answers[0]);

        Assert.Contains(options, o => o.Text == "was" && o.Error == ErrorType.OtherTense);
    }

    /// <summary>Second review §5: a participle gap of a verb with both auxiliaries takes the one in the sentence.</summary>
    [Fact]
    public void Participle_gap_takes_the_auxiliary_written_in_the_sentence()
    {
        var lopen = Store.Sentences.Single(s => s.Id == "s-0016");

        Assert.Equal(Werkwoorden.Domain.Verbs.Auxiliary.Zijn, Question(lopen.Id).CorrectAuxiliary);
    }

    [Fact]
    public void Imperfectum_has_no_auxiliary()
    {
        Assert.Null(Question(Store.Sentences.First(s => s.Tense == Tense.Imperfectum).Id).CorrectAuxiliary);
    }
}
