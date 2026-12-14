using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>
/// "Why?" explanations per mistake type, in simple Dutch with reviewed translations (feedback.json).
/// Templates use {verb}, {past}, {participle}, {wrong}, {correct}, {auxiliary}, {suffix}.
/// </summary>
public sealed class FeedbackTexts(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> templates)
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Templates { get; } = templates;

    public static string Key(ErrorType error) => error switch
    {
        ErrorType.Regularized => "regularized",
        ErrorType.OtherNumber => "otherNumber",
        ErrorType.ParticipleInsteadOfPast => "participleInsteadOfPast",
        ErrorType.PastInsteadOfParticiple => "pastInsteadOfParticiple",
        ErrorType.OtherAuxiliary => "otherAuxiliary",
        ErrorType.KofschipSwap => "kofschipSwap",
        _ => "otherTense",
    };

    /// <summary>The explanation in <paramref name="language"/>, or null if that language has none.</summary>
    public string? Explain(ErrorType error, string language, Verb verb, string wrong, string correct)
    {
        ArgumentNullException.ThrowIfNull(verb);
        if (!Templates.TryGetValue(Key(error), out var byLanguage) || !byLanguage.TryGetValue(language, out var template))
        {
            return null;
        }

        return template
            .Replace("{verb}", verb.DisplayInfinitive, StringComparison.Ordinal)
            .Replace("{past}", FormBuilder.Build(verb, Tense.Imperfectum, FormBuilder.ThirdPerson).ReferenceDisplay, StringComparison.Ordinal)
            .Replace("{participle}", verb.Participle, StringComparison.Ordinal)
            .Replace("{wrong}", wrong, StringComparison.Ordinal)
            .Replace("{correct}", correct, StringComparison.Ordinal)
            .Replace("{auxiliary}", AuxiliaryOf(verb, correct), StringComparison.Ordinal)
            .Replace("{suffix}", KofschipRule.PastSuffix(verb), StringComparison.Ordinal);
    }

    private static string AuxiliaryOf(Verb verb, string correct) =>
        correct is "ben" or "bent" or "is" or "zijn" or "was" or "waren" ? "zijn"
        : correct is "heb" or "hebt" or "heeft" or "hebben" or "had" or "hadden" ? "hebben"
        : verb.UsesZijn && !verb.UsesHebben ? "zijn" : "hebben";
}
