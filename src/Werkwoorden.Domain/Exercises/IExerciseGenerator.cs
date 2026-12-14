using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>Everything a mode needs to build its tasks for one session.</summary>
public sealed record ExerciseContext(
    VerbSetRequest Request,
    IReadOnlyList<Verb> Verbs,
    IReadOnlyList<Sentence> Sentences,
    IReadOnlyList<InvullenText> Texts,
    Random Random);

/// <summary>
/// One generator per mode (Kaarten, Kiezen, Invullen; Sprint, Omzetten … in v2).
/// Checking answers, points and progress are shared; a new mode = a new generator + a page component.
/// </summary>
public interface IExerciseGenerator<out TItem>
{
    /// <summary>Mode name as stored in progress (see <see cref="Progress.Modes"/>).</summary>
    string Mode { get; }

    IReadOnlyList<TItem> Generate(ExerciseContext context);
}
