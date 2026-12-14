namespace Werkwoorden.Domain.Grammar;

public enum Person
{
    Ik,
    Jij,
    U,
    Hij,
    Zij,
    Het,
    Men,
    Wij,
    Jullie,
    /// <summary>Third person plural: "zij", "ze" or a plural noun ("de kinderen").</summary>
    ZijPlural,
}

/// <summary>
/// The grammatical subject of a gap. <see cref="Inverted"/> is true when the verb comes
/// before "jij" ("Gisteren ben jij …"): then jij loses the -t in the present tense.
/// </summary>
public sealed record Subject(Person Person, bool Inverted = false)
{
    public bool IsPlural => Person is Person.Wij or Person.Jullie or Person.ZijPlural;

    /// <summary>Content code of a person: ik, jij, u, hij, zij, het, men, wij, jullie, zij-mv.</summary>
    public static Person ParsePerson(string code) => code.Trim().ToLowerInvariant() switch
    {
        "ik" => Person.Ik,
        "jij" or "je" => Person.Jij,
        "u" => Person.U,
        "hij" => Person.Hij,
        "zij" or "ze" => Person.Zij,
        "het" => Person.Het,
        "men" => Person.Men,
        "wij" or "we" => Person.Wij,
        "jullie" => Person.Jullie,
        "zij-mv" or "ze-mv" => Person.ZijPlural,
        _ => throw new FormatException($"Unknown subject '{code}'."),
    };

    public static bool TryParsePerson(string? code, out Person person)
    {
        person = default;
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        try
        {
            person = ParsePerson(code);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
