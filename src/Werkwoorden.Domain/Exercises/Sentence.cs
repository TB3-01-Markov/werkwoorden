using System.Globalization;
using System.Text.RegularExpressions;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>A piece of exercise text: literal text or a numbered input field ({0}, {1} …).</summary>
public sealed record TextSegment(string? Text, int? Field)
{
    public bool IsField => Field is not null;
}

/// <summary>
/// A sentence with gaps. Every {n} in <see cref="Text"/> is an input field and <see cref="Answers"/>[n]
/// lists the accepted answers for it, so the perfectum frame ("Ik {0} naar huis {1}") and separable
/// verbs need no special cases.
/// </summary>
public sealed partial record Sentence
{
    public required string Id { get; init; }

    public required string VerbId { get; init; }

    public required Tense Tense { get; init; }

    public required Subject Subject { get; init; }

    public required string Text { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Answers { get; init; }

    public Level Level { get; init; } = Level.A2;

    public int FieldCount => Answers.Count;

    public IReadOnlyList<TextSegment> Segments => Split(Text);

    /// <summary>
    /// The auxiliary written in the text (outside the gaps) for a perfect tense: "Ik ben … {0}." → zijn.
    /// Null when none or more than one of the verb's auxiliaries appears. The validator requires exactly
    /// one for a participle gap of a verb that takes both hebben and zijn.
    /// </summary>
    public Auxiliary? AuxiliaryInText(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        if (Tense == Tense.Imperfectum)
        {
            return null;
        }

        var words = WordRegex().Matches(PlaceholderRegex().Replace(Text, " ")).Select(m => m.Value.ToLowerInvariant()).ToHashSet();
        var found = verb.Auxiliaries
            .Where(a => FormBuilder.AuxiliaryForm(a, Tense, Subject).Options.Any(words.Contains))
            .ToList();
        return found.Count == 1 ? found[0] : null;
    }

    /// <summary>Numbers of all placeholders in the text, in order of appearance.</summary>
    public static IReadOnlyList<int> Placeholders(string text) =>
        PlaceholderRegex().Matches(text).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();

    public static IReadOnlyList<TextSegment> Split(string text)
    {
        var segments = new List<TextSegment>();
        var last = 0;
        foreach (Match match in PlaceholderRegex().Matches(text))
        {
            if (match.Index > last)
            {
                segments.Add(new TextSegment(text[last..match.Index], null));
            }

            segments.Add(new TextSegment(null, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)));
            last = match.Index + match.Length;
        }

        if (last < text.Length)
        {
            segments.Add(new TextSegment(text[last..], null));
        }

        return segments;
    }

    /// <summary>
    /// Turns a verb's example sentence (imperfectum) into a one-gap sentence, or null when the form
    /// cannot be found in it. The number of the form tells singular or plural.
    /// </summary>
    public static Sentence? FromExample(Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        foreach (var (form, subject) in new[] { (verb.ImperfectSingular, new Subject(Person.Hij)), (verb.ImperfectPlural, new Subject(Person.Wij)) })
        {
            var match = Regex.Match(verb.Example, $@"(?<![\p{{L}}]){Regex.Escape(form)}(?![\p{{L}}])", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return new Sentence
                {
                    Id = $"ex-{verb.Id}",
                    VerbId = verb.Id,
                    Tense = Tense.Imperfectum,
                    Subject = subject,
                    Text = string.Concat(verb.Example.AsSpan(0, match.Index), "{0}", verb.Example.AsSpan(match.Index + match.Length)),
                    Answers = [[match.Value]],
                    Level = verb.Level,
                };
            }
        }

        return null;
    }

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordRegex();
}
