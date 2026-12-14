namespace Werkwoorden.Domain.Scoring;

/// <summary>
/// Points grow with difficulty: the more you must recall yourself, the more points.
/// Kaarten give none (learning, not testing). A hint before answering halves the points;
/// "Why?" after answering is free. Five correct answers in a row give a bonus.
/// </summary>
public static class ScoreRules
{
    public const int KiezenCorrect = 1;
    public const int InvullenField = 2;
    public const int InvullenPerfectText = 3;
    public const int StreakLength = 5;
    public const int StreakBonus = 5;

    public static int WithHint(int points) => points / 2;

    /// <summary>Result of one answer: points earned (including any bonus) and the new streak.</summary>
    public static (int Points, int Streak, bool Bonus) Answer(int streak, bool correct, int basePoints)
    {
        if (!correct)
        {
            return (0, 0, false);
        }

        var newStreak = streak + 1;
        var bonus = newStreak % StreakLength == 0;
        return (basePoints + (bonus ? StreakBonus : 0), newStreak, bonus);
    }
}
