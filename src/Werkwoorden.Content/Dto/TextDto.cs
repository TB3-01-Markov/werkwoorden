using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content.Dto;

/// <summary>JSON shape of one record; converted to the domain model with file and id in error messages.</summary>
internal sealed class TextDto
{
    public string? Id { get; set; }
    public string? Theme { get; set; }
    public string? Level { get; set; }
    public string? Title { get; set; }
    public string? Text { get; set; }
    public List<GapDto>? Gaps { get; set; }

    public InvullenText ToText(string file)
    {
        var id = Id ?? throw new ContentException($"{file}: a text without id.");
        var gaps = new List<TextGap>();
        var field = 0;
        foreach (var (gap, index) in (Gaps ?? []).Select((g, i) => (g, i)))
        {
            var where = $"{file}: '{id}' gap {index + 1}";
            if (!Domain.Grammar.Subject.TryParsePerson(gap.Subject, out var person))
            {
                throw new ContentException($"{where}: invalid subject '{gap.Subject}'.");
            }

            var answers = (gap.Answers ?? []).Select(a => (IReadOnlyList<string>)a).ToList();
            gaps.Add(new TextGap
            {
                VerbId = gap.Verb ?? throw new ContentException($"{where}: no verb."),
                Tense = ContentLoader.ParseEnum<Tense>(gap.Tense, where, "tense"),
                Subject = new Subject(person, gap.Inverted),
                Answers = answers,
                FirstField = field,
            });
            field += answers.Count;
        }

        return new InvullenText
        {
            Id = id,
            Theme = Theme ?? string.Empty,
            Level = ContentLoader.ParseEnum<Level>(Level, $"{file}: '{id}'", "level"),
            Title = Title ?? string.Empty,
            Text = Text ?? string.Empty,
            Gaps = gaps,
        };
    }
}
