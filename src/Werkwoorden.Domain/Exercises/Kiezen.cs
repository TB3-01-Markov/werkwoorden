using Werkwoorden.Domain.Common;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>One Kiezen task: a sentence with one gap and four options.</summary>
public sealed record KiezenQuestion(Sentence Sentence, Verb Verb, IReadOnlyList<AnswerOption> Options)
{
    public string Correct => Options.First(o => o.IsCorrect).Text;

    /// <summary>
    /// The auxiliary the correct answer uses: found from the sentence's tense and subject,
    /// so "Why?" can name hebben or zijn without guessing from spelling. Null in imperfectum.
    /// When the gap is the participle, the auxiliary is the one written in the sentence
    /// ("Ik ben gisteren naar huis {0}." → zijn), also for verbs that take both.
    /// </summary>
    public Auxiliary? CorrectAuxiliary
    {
        get
        {
            if (Sentence.Tense == Tense.Imperfectum)
            {
                return null;
            }

            foreach (var auxiliary in Verb.Auxiliaries)
            {
                if (FormBuilder.AuxiliaryForm(auxiliary, Sentence.Tense, Sentence.Subject).Accepts(Correct))
                {
                    return auxiliary;
                }
            }

            return Verb.Auxiliaries.Count == 1 ? Verb.Auxiliaries[0] : Sentence.AuxiliaryInText(Verb);
        }
    }
}

/// <summary>Builds a Kiezen series from the verbs of a set: written sentences first, the verbs' examples as backup.</summary>
public sealed class KiezenGenerator : IExerciseGenerator<KiezenQuestion>
{
    public const int SeriesLength = 10;

    public string Mode => Modes.Kiezen;

    public IReadOnlyList<KiezenQuestion> Generate(ExerciseContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Generate(context.Verbs, context.Sentences, context.Random);
    }

    public static IReadOnlyList<KiezenQuestion> Generate(
        IReadOnlyList<Verb> verbs,
        IEnumerable<Sentence> sentences,
        Random random,
        int count = SeriesLength)
    {
        ArgumentNullException.ThrowIfNull(verbs);
        ArgumentNullException.ThrowIfNull(sentences);
        ArgumentNullException.ThrowIfNull(random);

        var byId = verbs.ToDictionary(v => v.Id, StringComparer.Ordinal);
        var items = sentences
            .Where(s => s.FieldCount == 1 && byId.ContainsKey(s.VerbId))
            .Concat(verbs.Select(Sentence.FromExample).OfType<Sentence>())
            .ToList();

        // First one item per verb (more different verbs), then the rest.
        var shuffled = items.Shuffled(random);
        var ordered = shuffled.GroupBy(s => s.VerbId)
            .SelectMany(g => g.Select((s, i) => (s, i)))
            .OrderBy(x => x.i)
            .Select(x => x.s);

        return ordered
            .Take(count)
            .Select(s => new KiezenQuestion(s, byId[s.VerbId], DistractorBuilder.Options(byId[s.VerbId], s.Tense, s.Subject, s.Answers[0].ToList(), random)))
            .ToList();
    }

    /// <summary>"lopen · imperfectum" under the sentence.</summary>
    public static string Hint(KiezenQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return $"{question.Verb.DisplayInfinitive} · {question.Sentence.Tense.ToString().ToLowerInvariant()}";
    }
}
