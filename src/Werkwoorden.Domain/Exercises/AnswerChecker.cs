using Werkwoorden.Domain.Scoring;
using Werkwoorden.Domain.Text;

namespace Werkwoorden.Domain.Exercises;

public enum FieldVerdict
{
    Correct,

    /// <summary>Right except for a missing trema or accent (geeindigd for geëindigd): counted, with a note.</summary>
    CorrectWithNote,

    Wrong,
}

public sealed record FieldResult(int Field, string Input, FieldVerdict Verdict, string Expected, bool Hinted, int Points)
{
    public bool IsCorrect => Verdict != FieldVerdict.Wrong;
}

public sealed record TextResult(IReadOnlyList<FieldResult> Fields, bool Perfect, int Points)
{
    public int CorrectCount => Fields.Count(f => f.IsCorrect);
}

/// <summary>
/// Checks typed answers. Case and extra spaces are ignored; a missing trema is accepted with a note.
/// Typos are not accepted: the check is strict, otherwise "loopte" could pass as a typo of "liep".
/// </summary>
public static class AnswerChecker
{
    public static FieldVerdict Check(string? input, IReadOnlyList<string> accepted)
    {
        ArgumentNullException.ThrowIfNull(accepted);
        var clean = TextNormalizer.Clean(input);
        if (clean.Length == 0)
        {
            return FieldVerdict.Wrong;
        }

        if (accepted.Any(a => TextNormalizer.Clean(a) == clean))
        {
            return FieldVerdict.Correct;
        }

        var folded = TextNormalizer.Fold(input);
        return accepted.Any(a => TextNormalizer.Fold(a) == folded) ? FieldVerdict.CorrectWithNote : FieldVerdict.Wrong;
    }

    /// <summary>
    /// Checks all fields of a text: +2 per correct field (half with a hint), +3 if the whole text has no mistakes.
    /// </summary>
    public static TextResult CheckText(InvullenText text, IReadOnlyList<string?> inputs, IReadOnlyList<bool> hinted)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(hinted);

        var fields = new List<FieldResult>();
        for (var field = 0; field < text.FieldCount; field++)
        {
            var accepted = text.AnswersOf(field);
            var input = field < inputs.Count ? inputs[field] ?? string.Empty : string.Empty;
            var hint = field < hinted.Count && hinted[field];
            var verdict = Check(input, accepted);
            var points = verdict == FieldVerdict.Wrong ? 0
                : hint ? ScoreRules.WithHint(ScoreRules.InvullenField)
                : ScoreRules.InvullenField;
            fields.Add(new FieldResult(field, input.Trim(), verdict, accepted[0], hint, points));
        }

        var perfect = fields.All(f => f.IsCorrect);
        return new TextResult(fields, perfect, fields.Sum(f => f.Points) + (perfect ? ScoreRules.InvullenPerfectText : 0));
    }
}
