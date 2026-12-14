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
    /// <param name="auxiliary">The auxiliary of the correct answer, when the task is about perfectum or plusquamperfectum.</param>
    public string? Explain(ErrorType error, string language, Verb verb, string wrong, string correct, Auxiliary? auxiliary = null)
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
            .Replace("{auxiliary}", AuxiliaryName(auxiliary ?? verb.Auxiliaries[0]), StringComparison.Ordinal)
            .Replace("{suffix}", KofschipRule.PastSuffix(verb), StringComparison.Ordinal);
    }

    private static string AuxiliaryName(Auxiliary auxiliary) => auxiliary == Auxiliary.Zijn ? "zijn" : "hebben";
}
