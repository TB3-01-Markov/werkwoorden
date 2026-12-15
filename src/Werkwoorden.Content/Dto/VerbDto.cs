using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content.Dto;

/// <summary>JSON shape of one record; converted to the domain model with file and id in error messages.</summary>
internal sealed class VerbDto
{
    public string? Id { get; set; }
    public string? ImperfectSingular { get; set; }
    public string? ImperfectPlural { get; set; }
    public string? Participle { get; set; }
    public List<string>? Auxiliary { get; set; }
    public string? Type { get; set; }
    public string? SeparablePrefix { get; set; }
    public string? Prefix { get; set; }
    public bool Reflexive { get; set; }
    public int FrequencyRank { get; set; }
    public string? Level { get; set; }
    public List<string>? Themes { get; set; }
    public string? Icon { get; set; }
    public string? Example { get; set; }

    public Verb ToVerb()
    {
        var id = Id ?? throw new ContentException("verbs.json: a verb without id.");
        var where = $"verbs.json: '{id}'";
        return new Verb
        {
            Id = id,
            ImperfectSingular = ImperfectSingular ?? string.Empty,
            ImperfectPlural = ImperfectPlural ?? string.Empty,
            Participle = Participle ?? string.Empty,
            Auxiliaries = (Auxiliary ?? []).Select(a => ContentLoader.ParseEnum<Auxiliary>(a, where, "auxiliary")).ToList(),
            Type = ContentLoader.ParseEnum<VerbType>(Type, where, "type"),
            SeparablePrefix = string.IsNullOrWhiteSpace(SeparablePrefix) ? null : SeparablePrefix,
            InseparablePrefix = string.IsNullOrWhiteSpace(Prefix) ? null : Prefix,
            Reflexive = Reflexive,
            FrequencyRank = FrequencyRank,
            Level = ContentLoader.ParseEnum<Level>(Level, where, "level"),
            Themes = Themes ?? [],
            Icon = string.IsNullOrWhiteSpace(Icon) ? null : Icon,
            Example = Example ?? string.Empty,
        };
    }
}
