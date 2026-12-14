using Werkwoorden.Content;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Tests.Domain;

/// <summary>
/// ’t kofschip on the whole verb list. Weak verbs: the rule must give the stored forms. Strong and mixed
/// verbs: their "regularized" forms are Kiezen distractors, kept in a snapshot file so every change is
/// visible in review (set UPDATE_SNAPSHOTS=1 to rewrite it).
/// </summary>
public class RegularFormsTests
{
    private static readonly ContentStore Content = ContentStore.Load();

    /// <summary>Weak verbs on -eren whose stem the spelling rule gets wrong (D-47); the stored forms are used.</summary>
    private static readonly HashSet<string> KnownExceptions = new(StringComparer.Ordinal) { "proberen", "studeren", "solliciteren" };

    [Fact]
    public void Weak_verbs_follow_the_rule()
    {
        var wrong = Content.Verbs
            .Where(v => v.Type == VerbType.Weak && !KnownExceptions.Contains(v.Id))
            .Select(v => (Verb: v, Forms: KofschipRule.RegularForms(v)))
            .Where(x => x.Forms != (x.Verb.ImperfectSingular, x.Verb.ImperfectPlural, x.Verb.Participle))
            .Select(x => $"{x.Verb.Id}: {x.Forms.Singular} / {x.Forms.Participle}, stored {x.Verb.ImperfectSingular} / {x.Verb.Participle}")
            .ToList();

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Regularized_strong_and_mixed_verbs_match_the_snapshot()
    {
        var actual = string.Join("\n", Content.Verbs
            .Where(v => v.Type != VerbType.Weak)
            .Select(v => (v.Id, Forms: KofschipRule.RegularForms(v)))
            .Select(x => $"{x.Id}: {x.Forms.Singular} {x.Forms.Plural} {x.Forms.Participle}")) + "\n";
        var file = Path.Combine(SnapshotDirectory(), "regular-forms.txt");

        if (Environment.GetEnvironmentVariable("UPDATE_SNAPSHOTS") == "1")
        {
            File.WriteAllText(file, actual);
        }

        Assert.Equal(File.ReadAllText(file).ReplaceLineEndings("\n"), actual);
    }

    private static string SnapshotDirectory([System.Runtime.CompilerServices.CallerFilePath] string path = "") =>
        Path.GetDirectoryName(path)!;
}
