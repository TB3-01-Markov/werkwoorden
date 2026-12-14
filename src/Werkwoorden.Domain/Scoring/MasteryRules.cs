using Werkwoorden.Domain.Progress;

namespace Werkwoorden.Domain.Scoring;

/// <summary>
/// A verb is mastered after 3 correct answers in a row that come from at least 2 different modes
/// (Kiezen, Invullen …). Kaarten do not count: they are self-assessment. A wrong answer restarts the streak;
/// a verb that is mastered stays mastered.
/// </summary>
public static class MasteryRules
{
    public const int StreakNeeded = 3;
    public const int ModesNeeded = 2;

    public static void Apply(VerbStat stat, string mode, bool correct)
    {
        ArgumentNullException.ThrowIfNull(stat);
        if (mode == Modes.Kaarten)
        {
            return;
        }

        if (!correct)
        {
            stat.CorrectStreak = 0;
            stat.ModesInStreak.Clear();
            return;
        }

        stat.CorrectStreak++;
        if (!stat.ModesInStreak.Contains(mode))
        {
            stat.ModesInStreak.Add(mode);
        }

        if (stat.CorrectStreak >= StreakNeeded && stat.ModesInStreak.Count >= ModesNeeded)
        {
            stat.Mastered = true;
        }
    }
}
