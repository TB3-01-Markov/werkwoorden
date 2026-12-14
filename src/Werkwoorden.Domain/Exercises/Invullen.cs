using Werkwoorden.Domain.Common;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>
/// One verb gap in a text: one field (imperfectum) or two (perfectum frame "ben … gelopen",
/// separable verb "belde … op"). <see cref="Answers"/> has the accepted answers per field.
/// </summary>
public sealed record TextGap
{
    public required string VerbId { get; init; }

    public required Tense Tense { get; init; }

    public required Subject Subject { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Answers { get; init; }

    /// <summary>Number of the first field of this gap in the text.</summary>
    public int FirstField { get; init; }

    public int FieldCount => Answers.Count;

    public IEnumerable<int> Fields => Enumerable.Range(FirstField, FieldCount);

    public int LastField => FirstField + FieldCount - 1;
}

/// <summary>A connected text with gaps for Invullen. Fields are numbered {0}, {1} … across all gaps.</summary>
public sealed record InvullenText
{
    public required string Id { get; init; }

    public required string Theme { get; init; }

    public required Level Level { get; init; }

    public required string Title { get; init; }

    public required string Text { get; init; }

    public required IReadOnlyList<TextGap> Gaps { get; init; }

    public int FieldCount => Gaps.Sum(g => g.FieldCount);

    public IReadOnlyList<TextSegment> Segments => Sentence.Split(Text);

    public TextGap GapOf(int field) => Gaps.First(g => field >= g.FirstField && field <= g.LastField);

    public IReadOnlyList<string> AnswersOf(int field)
    {
        var gap = GapOf(field);
        return gap.Answers[field - gap.FirstField];
    }
}

/// <summary>Chooses the texts for an Invullen session.</summary>
public sealed class InvullenGenerator : IExerciseGenerator<InvullenText>
{
    public const int MaxTexts = 5;

    public string Mode => Modes.Invullen;

    public IReadOnlyList<InvullenText> Generate(ExerciseContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Pick(context.Texts, context.Request, context.Verbs, context.Random);
    }

    /// <summary>
    /// A theme gives the texts of that theme. Any other set gives random texts of the right level
    /// (up to the set's level filter), preferring texts with verbs from the set.
    /// </summary>
    public static IReadOnlyList<InvullenText> Pick(
        IReadOnlyList<InvullenText> texts, VerbSetRequest request, IReadOnlyList<Verb> setVerbs, Random random)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(setVerbs);

        if (!request.Random && request.VerbIds.Count == 0 && request.Filter.Theme is { } theme)
        {
            var themed = texts.Where(t => string.Equals(t.Theme, theme, StringComparison.OrdinalIgnoreCase)).ToList();
            if (themed.Count > 0)
            {
                return themed.Shuffled(random).Take(MaxTexts).ToList();
            }
        }

        var level = request.Filter.Level;
        var ids = setVerbs.Select(v => v.Id).ToHashSet(StringComparer.Ordinal);
        return texts.Where(t => level is null || t.Level <= level).Shuffled(random)
            .OrderByDescending(t => t.Gaps.Count(g => ids.Contains(g.VerbId)))
            .Take(MaxTexts)
            .ToList();
    }
}
