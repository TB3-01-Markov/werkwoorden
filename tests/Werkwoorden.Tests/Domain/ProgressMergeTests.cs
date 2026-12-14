using Werkwoorden.Domain.Progress;

namespace Werkwoorden.Tests.Domain;

public class ProgressMergeTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Points_from_both_tabs_add_up()
    {
        var stored = new ProgressSnapshot { Points = 50 };   // the other tab went from 10 to 50
        var local = new ProgressSnapshot { Points = 13 };    // this tab went from 10 to 13

        ProgressMerge.Into(local, stored, T0, pointsEarned: 3);

        Assert.Equal(53, local.Points);
    }

    [Fact]
    public void Verbs_touched_here_win_others_come_from_storage()
    {
        var stored = new ProgressSnapshot();
        stored.Verbs["lopen"] = new VerbStat { CorrectStreak = 2, LastSeen = T0.AddMinutes(1) };
        stored.Verbs["gaan"] = new VerbStat { CorrectStreak = 5, LastSeen = T0.AddMinutes(2) };
        var local = new ProgressSnapshot();
        local.Verbs["lopen"] = new VerbStat { CorrectStreak = 1, LastSeen = T0.AddMinutes(3) };  // touched here, newer
        local.Verbs["gaan"] = new VerbStat { CorrectStreak = 0, LastSeen = T0.AddMinutes(-5) };  // old copy, not touched
        local.Verbs["zijn"] = new VerbStat { CorrectStreak = 1, LastSeen = T0.AddMinutes(1) };

        ProgressMerge.Into(local, stored, T0, 0);

        Assert.Equal(1, local.Verbs["lopen"].CorrectStreak);
        Assert.Equal(5, local.Verbs["gaan"].CorrectStreak);
        Assert.Equal(1, local.Verbs["zijn"].CorrectStreak);
    }

    [Fact]
    public void Mistakes_are_combined_without_duplicates()
    {
        var stored = new ProgressSnapshot();
        stored.AddMistake("lopen", Modes.Kiezen, "s-1", T0.AddMinutes(1));
        stored.AddMistake("gaan", Modes.Kiezen, "s-2", T0.AddMinutes(2));
        var local = new ProgressSnapshot();
        local.AddMistake("lopen", Modes.Kiezen, "s-1", T0.AddMinutes(3));
        local.AddMistake("zijn", Modes.Invullen, "t#0", T0.AddMinutes(4));
        local.AddMistake("old", Modes.Kaarten, null, T0.AddMinutes(-1));   // before the last save: already stored or removed

        ProgressMerge.Into(local, stored, T0, 0);

        Assert.Equal(["gaan", "lopen", "zijn"], local.Mistakes.Select(m => m.VerbId));
    }

    [Fact]
    public void A_reset_in_another_tab_keeps_only_new_answers()
    {
        var local = new ProgressSnapshot { Points = 103 };
        local.Verbs["gaan"] = new VerbStat { CorrectStreak = 3, LastSeen = T0.AddMinutes(-10) };
        local.Verbs["lopen"] = new VerbStat { CorrectStreak = 1, LastSeen = T0.AddMinutes(1) };

        ProgressMerge.Into(local, new ProgressSnapshot(), T0, pointsEarned: 3);

        Assert.Equal(3, local.Points);
        Assert.Equal(["lopen"], local.Verbs.Keys);
    }
}
