using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;

namespace Werkwoorden.Tests.Domain;

public class AnswerCheckerTests
{
    [Theory]
    [InlineData("liep", FieldVerdict.Correct)]
    [InlineData("  LIEP ", FieldVerdict.Correct)]
    [InlineData("loopte", FieldVerdict.Wrong)]
    [InlineData("liepp", FieldVerdict.Wrong)]
    [InlineData("", FieldVerdict.Wrong)]
    [InlineData(null, FieldVerdict.Wrong)]
    public void Case_and_spaces_do_not_matter_but_typos_do(string? input, FieldVerdict expected)
    {
        Assert.Equal(expected, AnswerChecker.Check(input, ["liep"]));
    }

    [Fact]
    public void Missing_trema_is_counted_with_a_note()
    {
        Assert.Equal(FieldVerdict.CorrectWithNote, AnswerChecker.Check("geeindigd", ["geëindigd"]));
        Assert.Equal(FieldVerdict.Correct, AnswerChecker.Check("geëindigd", ["geëindigd"]));
    }

    [Fact]
    public void Any_listed_answer_is_accepted()
    {
        Assert.Equal(FieldVerdict.Correct, AnswerChecker.Check("ben", ["ben", "heb"]));
        Assert.Equal(FieldVerdict.Correct, AnswerChecker.Check("heb", ["ben", "heb"]));
    }

    [Fact]
    public void Text_gives_two_per_field_and_three_for_no_mistakes()
    {
        var text = ContentStore.Load().Texts.First(t => t.Theme == "beweging");
        var answers = Enumerable.Range(0, text.FieldCount).Select(f => text.AnswersOf(f)[0]).ToArray();

        var perfect = AnswerChecker.CheckText(text, answers, new bool[text.FieldCount]);
        Assert.True(perfect.Perfect);
        Assert.Equal(text.FieldCount * 2 + 3, perfect.Points);

        answers[0] = "was";
        var hinted = new bool[text.FieldCount];
        hinted[1] = true;
        var withMistake = AnswerChecker.CheckText(text, answers, hinted);
        Assert.False(withMistake.Perfect);
        Assert.Equal((text.FieldCount - 2) * 2 + 1, withMistake.Points);
    }

    /// <summary>"ë" typed as e + combining diaeresis is the same answer (second review, N-06).</summary>
    [Fact]
    public void Decomposed_trema_is_a_correct_answer_without_a_note()
    {
        var decomposed = "ge\u0065\u0308indigd";

        Assert.Equal(FieldVerdict.Correct, AnswerChecker.Check(decomposed, ["geëindigd"]));
    }
}
