using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content.Dto;

/// <summary>JSON shape of one record; converted to the domain model with file and id in error messages.</summary>
internal sealed class SentenceDto
{
    public string? Id { get; set; }
    public string? Verb { get; set; }
    public string? Tense { get; set; }
    public string? Subject { get; set; }
    public bool Inverted { get; set; }
    public string? Text { get; set; }
    public List<List<string>>? Answers { get; set; }
    public string? Level { get; set; }

    public Sentence ToSentence(string file)
    {
        var id = Id ?? throw new ContentException($"{file}: a sentence without id.");
        if (!Domain.Grammar.Subject.TryParsePerson(Subject, out var person))
        {
            throw new ContentException($"{file}: '{id}': invalid subject '{Subject}'.");
        }

        return new Sentence
        {
            Id = id,
            VerbId = Verb ?? throw new ContentException($"{file}: '{id}': no verb."),
            Tense = ContentLoader.ParseEnum<Tense>(Tense, $"{file}: '{id}'", "tense"),
            Subject = new Subject(person, Inverted),
            Text = Text ?? string.Empty,
            Answers = (Answers ?? []).Select(a => (IReadOnlyList<string>)a).ToList(),
            Level = Level is null ? Domain.Verbs.Level.A2 : ContentLoader.ParseEnum<Level>(Level, $"{file}: '{id}'", "level"),
        };
    }
}
