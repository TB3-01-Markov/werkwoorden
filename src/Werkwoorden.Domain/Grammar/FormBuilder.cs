using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Grammar;

/// <summary>One word of a verb phrase with all spellings that are correct for it ("u hebt" / "u heeft").</summary>
public sealed record FormPart(IReadOnlyList<string> Options)
{
    public FormPart(string spelling)
        : this([spelling])
    {
    }

    public string Main => Options[0];

    public bool Accepts(string value) => Options.Contains(value, StringComparer.Ordinal);
}

/// <summary>
/// The verb part of a clause, in sentence order: "ben … gelopen", "belde … op".
/// <see cref="Auxiliary"/> is set for perfectum and plusquamperfectum.
/// </summary>
public sealed record VerbPhrase(Auxiliary? Auxiliary, IReadOnlyList<FormPart> Parts)
{
    public string Display => string.Join(" ", Parts.Select(p => p.Main));

    /// <summary>Form as printed in a reference table: separable imperfectum shows the gap ("belde … op").</summary>
    public string ReferenceDisplay =>
        Auxiliary is null && Parts.Count == 2 ? $"{Parts[0].Main} … {Parts[1].Main}" : Display;
}

/// <summary>
/// Builds every verb form from the reference data, so forms are stored in one place only.
/// Perfectum and plusquamperfectum are auxiliary + participle; separable verbs split in imperfectum.
/// </summary>
public static class FormBuilder
{
    /// <summary>The subject used for reference tables: hij/zij/het.</summary>
    public static readonly Subject ThirdPerson = new(Person.Hij);

    public static VerbPhrase Build(Verb verb, Tense tense, Subject subject, Auxiliary? auxiliary = null)
    {
        ArgumentNullException.ThrowIfNull(verb);
        ArgumentNullException.ThrowIfNull(subject);

        if (tense == Tense.Imperfectum)
        {
            var form = subject.IsPlural ? verb.ImperfectPlural : verb.ImperfectSingular;
            return verb.IsSeparable
                ? new VerbPhrase(null, [new FormPart(form), new FormPart(verb.SeparablePrefix!)])
                : new VerbPhrase(null, [new FormPart(form)]);
        }

        var aux = auxiliary ?? verb.Auxiliaries[0];
        if (!verb.Auxiliaries.Contains(aux))
        {
            throw new ArgumentException($"'{verb.Id}' is not used with {aux}.", nameof(auxiliary));
        }

        return new VerbPhrase(aux, [AuxiliaryForm(aux, tense, subject), new FormPart(verb.Participle)]);
    }

    /// <summary>One phrase per auxiliary the verb allows ("heeft gelopen", "is gelopen").</summary>
    public static IReadOnlyList<VerbPhrase> BuildAll(Verb verb, Tense tense, Subject subject)
    {
        ArgumentNullException.ThrowIfNull(verb);
        return tense == Tense.Imperfectum
            ? [Build(verb, tense, subject)]
            : verb.Auxiliaries.Select(aux => Build(verb, tense, subject, aux)).ToList();
    }

    /// <summary>
    /// Perfectum of a modal verb with another infinitive: the modal stays an infinitive
    /// ("Ik heb moeten werken"). Returns auxiliary + modal infinitive; the main infinitive follows in the text.
    /// </summary>
    public static VerbPhrase BuildDoubleInfinitive(Verb modal, Tense tense, Subject subject)
    {
        ArgumentNullException.ThrowIfNull(modal);
        if (tense == Tense.Imperfectum)
        {
            throw new ArgumentException("A double infinitive exists only in perfect tenses.", nameof(tense));
        }

        return new VerbPhrase(Auxiliary.Hebben, [AuxiliaryForm(Auxiliary.Hebben, tense, subject), new FormPart(modal.Infinitive)]);
    }

    /// <summary>The finite form of hebben or zijn: present for perfectum, past for plusquamperfectum.</summary>
    public static FormPart AuxiliaryForm(Auxiliary auxiliary, Tense tense, Subject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        if (tense == Tense.Plusquamperfectum)
        {
            return auxiliary == Auxiliary.Hebben
                ? new FormPart(subject.IsPlural ? "hadden" : "had")
                : new FormPart(subject.IsPlural ? "waren" : "was");
        }

        if (tense != Tense.Perfectum)
        {
            throw new ArgumentException("Auxiliaries are used in perfectum and plusquamperfectum only.", nameof(tense));
        }

        return (auxiliary, subject.Person) switch
        {
            (Auxiliary.Hebben, Person.Ik) => new FormPart("heb"),
            (Auxiliary.Hebben, Person.Jij) => new FormPart(subject.Inverted ? "heb" : "hebt"),
            (Auxiliary.Hebben, Person.U) => new FormPart(["hebt", "heeft"]),
            (Auxiliary.Hebben, Person.Hij or Person.Zij or Person.Het or Person.Men) => new FormPart("heeft"),
            (Auxiliary.Hebben, _) => new FormPart("hebben"),
            (Auxiliary.Zijn, Person.Ik) => new FormPart("ben"),
            (Auxiliary.Zijn, Person.Jij) => new FormPart(subject.Inverted ? "ben" : "bent"),
            (Auxiliary.Zijn, Person.U) => new FormPart("bent"),
            (Auxiliary.Zijn, Person.Hij or Person.Zij or Person.Het or Person.Men) => new FormPart("is"),
            (Auxiliary.Zijn, _) => new FormPart("zijn"),
            _ => throw new ArgumentOutOfRangeException(nameof(auxiliary)),
        };
    }
}
