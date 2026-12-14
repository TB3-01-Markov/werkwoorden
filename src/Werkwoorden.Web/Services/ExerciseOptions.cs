namespace Werkwoorden.Web.Services;

/// <summary>Timing of the exercises (section "Exercises" in appsettings; tests shorten it).</summary>
public sealed class ExerciseOptions
{
    /// <summary>Wait after a correct Kiezen answer before the next question.</summary>
    public int AutoNextDelayMs { get; set; } = 1500;

    /// <summary>Pause after the last key before the verb list searches (0 = at once).</summary>
    public int SearchDelayMs { get; set; } = 250;
}
