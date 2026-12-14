using Werkwoorden.Domain.Common;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>The kind of typical mistake a wrong option represents. Drives the "Why?" link.</summary>
public enum ErrorType
{
    /// <summary>An irregular verb made regular: loopte instead of liep.</summary>
    Regularized,

    /// <summary>Wrong number: liepen instead of liep.</summary>
    OtherNumber,

    /// <summary>Participle instead of imperfectum: gelopen instead of liep.</summary>
    ParticipleInsteadOfPast,

    /// <summary>Imperfectum instead of participle: liep instead of gelopen.</summary>
    PastInsteadOfParticiple,

    /// <summary>Wrong auxiliary: heeft gegaan instead of is gegaan.</summary>
    OtherAuxiliary,

    /// <summary>-te and -de swapped: werkde instead of werkte.</summary>
    KofschipSwap,

    /// <summary>A form of another tense.</summary>
    OtherTense,
}

/// <summary>Which word of the verb phrase a one-field gap asks for.</summary>
public enum GapRole
{
    /// <summary>The imperfectum form.</summary>
    Finite,

    /// <summary>hebben/zijn in perfectum or plusquamperfectum.</summary>
    Auxiliary,

    /// <summary>The past participle.</summary>
    Participle,
}

public sealed record AnswerOption(string Text, ErrorType? Error)
{
    public bool IsCorrect => Error is null;
}

/// <summary>Builds wrong options for Kiezen from the verb's own data: typical mistakes, never random words.</summary>
public static class DistractorBuilder
{
    public const int OptionCount = 4;

    /// <summary>The theory section (and anchor) that explains a mistake.</summary>
    public static string RuleLink(ErrorType error, Verb verb)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return error switch
        {
            ErrorType.Regularized => "onregelmatige-werkwoorden#geen-te-de",
            ErrorType.OtherNumber => "tijden#meervoud",
            ErrorType.ParticipleInsteadOfPast or ErrorType.PastInsteadOfParticiple => "tijden#deelwoord",
            ErrorType.OtherAuxiliary => "hebben-of-zijn",
            ErrorType.KofschipSwap => KofschipAnchor(verb),
            _ => "tijden",
        };
    }

    /// <summary>Which word of the phrase <paramref name="answer"/> is.</summary>
    public static GapRole RoleOf(Verb verb, Tense tense, Subject subject, string answer)
    {
        if (tense == Tense.Imperfectum)
        {
            return GapRole.Finite;
        }

        var isAux = FormBuilder.BuildAll(verb, tense, subject).Any(p => p.Parts[0].Accepts(answer));
        return isAux ? GapRole.Auxiliary : GapRole.Participle;
    }

    /// <summary>Three wrong options, most typical first; never equal to an accepted answer.</summary>
    public static IReadOnlyList<AnswerOption> Distractors(
        Verb verb, Tense tense, Subject subject, GapRole role, IReadOnlyCollection<string> accepted)
    {
        ArgumentNullException.ThrowIfNull(verb);
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(accepted);

        var correct = accepted.First();
        var candidates = role switch
        {
            GapRole.Finite => FiniteCandidates(verb, subject, correct),
            GapRole.Participle => ParticipleCandidates(verb),
            _ => AuxiliaryCandidates(verb, tense, subject, correct),
        };

        var acceptedSet = new HashSet<string>(accepted, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return candidates
            .Where(c => !string.IsNullOrWhiteSpace(c.Text) && !acceptedSet.Contains(c.Text) && seen.Add(c.Text))
            .Take(OptionCount - 1)
            .ToList();
    }

    /// <summary>Correct answer plus three distractors, shuffled.</summary>
    public static IReadOnlyList<AnswerOption> Options(
        Verb verb, Tense tense, Subject subject, IReadOnlyCollection<string> accepted, Random random)
    {
        ArgumentNullException.ThrowIfNull(accepted);
        var role = RoleOf(verb, tense, subject, accepted.First());
        var options = new List<AnswerOption> { new(accepted.First(), null) };
        options.AddRange(Distractors(verb, tense, subject, role, accepted));
        return options.Shuffled(random);
    }

    /// <summary>Swaps -te/-de (and -t/-d at the end of a participle).</summary>
    public static string SwapKofschip(string form)
    {
        ArgumentNullException.ThrowIfNull(form);
        foreach (var (from, to) in new[] { ("ten", "den"), ("den", "ten"), ("te", "de"), ("de", "te") })
        {
            if (form.EndsWith(from, StringComparison.Ordinal))
            {
                return form[..^from.Length] + to;
            }
        }

        return form.EndsWith('t') ? form[..^1] + "d"
            : form.EndsWith('d') ? form[..^1] + "t"
            : form;
    }

    private static IEnumerable<AnswerOption> FiniteCandidates(Verb verb, Subject subject, string correct)
    {
        var regular = KofschipRule.RegularForms(verb);
        if (verb.Type == VerbType.Weak)
        {
            yield return new AnswerOption(SwapKofschip(correct), ErrorType.KofschipSwap);
        }
        else
        {
            yield return new AnswerOption(subject.IsPlural ? regular.Plural : regular.Singular, ErrorType.Regularized);
        }

        yield return new AnswerOption(subject.IsPlural ? verb.ImperfectSingular : verb.ImperfectPlural, ErrorType.OtherNumber);
        yield return new AnswerOption(verb.Participle, ErrorType.ParticipleInsteadOfPast);
        yield return new AnswerOption(SwapKofschip(subject.IsPlural ? regular.Plural : regular.Singular), ErrorType.KofschipSwap);
        yield return new AnswerOption(KofschipRule.MainInfinitive(verb), ErrorType.OtherTense);
    }

    private static IEnumerable<AnswerOption> ParticipleCandidates(Verb verb)
    {
        var regular = KofschipRule.RegularForms(verb);
        yield return verb.Type == VerbType.Weak
            ? new AnswerOption(SwapKofschip(verb.Participle), ErrorType.KofschipSwap)
            : new AnswerOption(regular.Participle, ErrorType.Regularized);
        yield return new AnswerOption(verb.ImperfectSingular, ErrorType.PastInsteadOfParticiple);
        yield return new AnswerOption(KofschipRule.MainInfinitive(verb), ErrorType.OtherTense);
        yield return new AnswerOption(SwapKofschip(regular.Participle), ErrorType.KofschipSwap);
        yield return new AnswerOption(verb.ImperfectPlural, ErrorType.PastInsteadOfParticiple);
    }

    /// <summary>
    /// Wrong auxiliaries. The auxiliary is the one of the correct answer, not the verb's first one:
    /// rijden takes hebben and zijn, and "is gereden" needs zijn (review B-09).
    /// </summary>
    private static IEnumerable<AnswerOption> AuxiliaryCandidates(Verb verb, Tense tense, Subject subject, string correct)
    {
        var used = verb.Auxiliaries.FirstOrDefault(a => FormBuilder.AuxiliaryForm(a, tense, subject).Accepts(correct), verb.Auxiliaries[0]);
        var other = used == Auxiliary.Hebben ? Auxiliary.Zijn : Auxiliary.Hebben;
        var bothPossible = verb.Auxiliaries.Count > 1;
        var otherTense = tense == Tense.Perfectum ? Tense.Plusquamperfectum : Tense.Perfectum;
        var otherNumber = subject.IsPlural ? new Subject(Person.Hij) : new Subject(Person.Wij);

        // For verbs that take both auxiliaries the sentence decides; the other auxiliary would be ambiguous.
        if (verb.Auxiliaries.Count == 1)
        {
            yield return new AnswerOption(FormBuilder.AuxiliaryForm(other, tense, subject).Main, ErrorType.OtherAuxiliary);
        }

        yield return new AnswerOption(FormBuilder.AuxiliaryForm(used, otherTense, subject).Main, ErrorType.OtherTense);
        yield return new AnswerOption(FormBuilder.AuxiliaryForm(used, tense, otherNumber).Main, ErrorType.OtherNumber);
        // With both auxiliaries possible, the other one is not "wrong auxiliary": only its tense is wrong.
        yield return new AnswerOption(FormBuilder.AuxiliaryForm(other, otherTense, subject).Main, bothPossible ? ErrorType.OtherTense : ErrorType.OtherAuxiliary);
        yield return new AnswerOption(FormBuilder.AuxiliaryForm(used, otherTense, otherNumber).Main, ErrorType.OtherTense);
    }

    private static string KofschipAnchor(Verb verb)
    {
        var raw = KofschipRule.RawStem(KofschipRule.MainInfinitive(verb));
        return raw.EndsWith('z') || raw.EndsWith('v') ? "kofschip#z-en-v"
            : raw.EndsWith('t') || raw.EndsWith('d') ? "kofschip#t-of-d"
            : "kofschip#regel";
    }
}
