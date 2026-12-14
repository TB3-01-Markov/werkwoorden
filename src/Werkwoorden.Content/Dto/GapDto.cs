using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content.Dto;

/// <summary>JSON shape of one record; converted to the domain model with file and id in error messages.</summary>
internal sealed class GapDto
{
    public string? Verb { get; set; }
    public string? Tense { get; set; }
    public string? Subject { get; set; }
    public bool Inverted { get; set; }
    public List<List<string>>? Answers { get; set; }
}
