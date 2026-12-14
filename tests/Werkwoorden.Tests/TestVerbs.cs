using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests;

/// <summary>Hand-made verbs so domain tests do not depend on content files.</summary>
internal static class TestVerbs
{
    public static readonly Verb Lopen = new()
    {
        Id = "lopen", ImperfectSingular = "liep", ImperfectPlural = "liepen", Participle = "gelopen",
        Auxiliaries = [Auxiliary.Hebben, Auxiliary.Zijn], Type = VerbType.Strong, FrequencyRank = 1,
        Level = Level.A1, Themes = ["beweging"], Icon = "1F6B6", Example = "Gisteren liep ik naar huis.",
    };

    public static readonly Verb Gaan = new()
    {
        Id = "gaan", ImperfectSingular = "ging", ImperfectPlural = "gingen", Participle = "gegaan",
        Auxiliaries = [Auxiliary.Zijn], Type = VerbType.Strong, FrequencyRank = 2,
        Level = Level.A1, Themes = ["beweging"], Example = "Ik ging naar huis.",
    };

    public static readonly Verb Werken = new()
    {
        Id = "werken", ImperfectSingular = "werkte", ImperfectPlural = "werkten", Participle = "gewerkt",
        Auxiliaries = [Auxiliary.Hebben], Type = VerbType.Weak, FrequencyRank = 3,
        Level = Level.A1, Themes = ["werk"], Example = "Ik werkte in een winkel.",
    };

    public static readonly Verb Wonen = new()
    {
        Id = "wonen", ImperfectSingular = "woonde", ImperfectPlural = "woonden", Participle = "gewoond",
        Auxiliaries = [Auxiliary.Hebben], Type = VerbType.Weak, FrequencyRank = 4,
        Level = Level.A1, Themes = ["huis"], Example = "Ik woonde in Gent.",
    };

    public static readonly Verb Opbellen = new()
    {
        Id = "opbellen", ImperfectSingular = "belde", ImperfectPlural = "belden", Participle = "opgebeld",
        Auxiliaries = [Auxiliary.Hebben], Type = VerbType.Weak, SeparablePrefix = "op", FrequencyRank = 5,
        Level = Level.A2, Themes = ["communicatie"], Example = "Ik belde mijn moeder op.",
    };

    public static readonly Verb Moeten = new()
    {
        Id = "moeten", ImperfectSingular = "moest", ImperfectPlural = "moesten", Participle = "gemoeten",
        Auxiliaries = [Auxiliary.Hebben], Type = VerbType.Strong, FrequencyRank = 6,
        Level = Level.A1, Themes = ["modaal"], Example = "Ik moest wachten.",
    };

    public static readonly Verb Eindigen = new()
    {
        Id = "eindigen", ImperfectSingular = "eindigde", ImperfectPlural = "eindigden", Participle = "geëindigd",
        Auxiliaries = [Auxiliary.Zijn], Type = VerbType.Weak, FrequencyRank = 7,
        Level = Level.A2, Themes = ["tijd"], Example = "De film eindigde laat.",
    };
}
