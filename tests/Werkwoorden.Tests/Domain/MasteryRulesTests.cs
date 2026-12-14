using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Scoring;

namespace Werkwoorden.Tests.Domain;

public class MasteryRulesTests
{
    [Fact]
    public void Three_correct_in_a_row_in_two_modes_masters_the_verb()
    {
        var stat = new VerbStat();

        MasteryRules.Apply(stat, Modes.Kiezen, true);
        MasteryRules.Apply(stat, Modes.Kiezen, true);
        Assert.False(stat.Mastered);
        MasteryRules.Apply(stat, Modes.Invullen, true);

        Assert.True(stat.Mastered);
    }

    [Fact]
    public void One_mode_is_not_enough()
    {
        var stat = new VerbStat();
        for (var i = 0; i < 5; i++)
        {
            MasteryRules.Apply(stat, Modes.Kiezen, true);
        }

        Assert.False(stat.Mastered);
    }

    [Fact]
    public void A_mistake_restarts_the_streak_and_cards_do_not_count()
    {
        var stat = new VerbStat();
        MasteryRules.Apply(stat, Modes.Kiezen, true);
        MasteryRules.Apply(stat, Modes.Invullen, true);
        MasteryRules.Apply(stat, Modes.Kiezen, false);
        MasteryRules.Apply(stat, Modes.Kaarten, true);
        MasteryRules.Apply(stat, Modes.Invullen, true);

        Assert.Equal(1, stat.CorrectStreak);
        Assert.False(stat.Mastered);
    }
}
