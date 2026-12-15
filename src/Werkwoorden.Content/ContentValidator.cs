using System.Text.RegularExpressions;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Grammar;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>
/// Rules that content must follow. Runs in the tests (so a content mistake makes CI red) and at startup.
/// Every message starts with the file and the record id.
/// </summary>
public static partial class ContentValidator
{
    public const int MinVerbsPerTheme = 8;

    /// <summary>Languages every theory section and explanation must be translated into.</summary>
    public static IReadOnlyList<string> EnabledLanguages => Domain.Languages.Translation;

    /// <param name="iconDirectory">Folder with the icon SVGs; null skips the icon check.</param>
    public static IReadOnlyList<string> Validate(ContentStore content, string? iconDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var errors = new List<string>();
        ValidateVerbs(content, iconDirectory, errors);
        ValidateThemes(content, errors);
        ValidateSentences(content, errors);
        ValidateTexts(content, errors);
        ValidateUitleg(content, errors);
        ValidateFeedback(content, errors);
        return errors;
    }

    /// <summary>Throws with all problems listed; used at startup.</summary>
    public static void EnsureValid(ContentStore content, string? iconDirectory = null)
    {
        var errors = Validate(content, iconDirectory);
        if (errors.Count > 0)
        {
            throw new ContentException("Content is invalid:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }
    }

    private static void ValidateVerbs(ContentStore content, string? iconDirectory, List<string> errors)
    {
        const string file = "verbs.json";
        foreach (var duplicate in content.Verbs.GroupBy(v => v.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            errors.Add($"{file}: '{duplicate.Key}': id is used {duplicate.Count()} times.");
        }

        var themeIds = content.Themes.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var verb in content.Verbs)
        {
            var at = $"{file}: '{verb.Id}'";
            if (string.IsNullOrWhiteSpace(verb.ImperfectSingular) || string.IsNullOrWhiteSpace(verb.ImperfectPlural) || string.IsNullOrWhiteSpace(verb.Participle))
            {
                errors.Add($"{at}: a form is missing (imperfectSingular, imperfectPlural or participle).");
            }

            if (verb.Auxiliaries.Count == 0)
            {
                errors.Add($"{at}: no auxiliary (hebben/zijn).");
            }

            if (string.IsNullOrWhiteSpace(verb.Example))
            {
                errors.Add($"{at}: no example sentence.");
            }
            else if (Sentence.FromExample(verb) is null)
            {
                errors.Add($"{at}: the example does not contain the imperfectum form '{verb.ImperfectSingular}' or '{verb.ImperfectPlural}'.");
            }

            if (verb.IsSeparable && !verb.Participle.StartsWith(verb.SeparablePrefix!, StringComparison.Ordinal))
            {
                errors.Add($"{at}: the participle of a separable verb must start with '{verb.SeparablePrefix}'.");
            }

            if (verb.Type == VerbType.Weak && verb.ImperfectSingular.Length > 0
                && !verb.ImperfectSingular.EndsWith(KofschipRule.PastSuffix(verb), StringComparison.Ordinal))
            {
                errors.Add($"{at}: weak verb, so ’t kofschip expects -{KofschipRule.PastSuffix(verb)} but the imperfectum is '{verb.ImperfectSingular}'.");
            }

            ValidatePrefix(verb, at, errors);

            foreach (var theme in verb.Themes.Where(t => !themeIds.Contains(t)))
            {
                errors.Add($"{at}: unknown theme '{theme}'.");
            }

            foreach (var language in ContentStore.TranslationLanguages.Where(l => !content.HasTranslation(verb.Id, l)))
            {
                errors.Add($"translations/{language}.json: '{verb.Id}': translation is missing.");
            }

            if (verb.Icon is not null && iconDirectory is not null && !File.Exists(Path.Combine(iconDirectory, $"{verb.Icon}.svg")))
            {
                errors.Add($"{at}: icon file '{verb.Icon}.svg' does not exist.");
            }
        }
    }

    /// <summary>
    /// The inseparable prefix (D-97) drives the "regularized" distractors: it must be a known prefix, start
    /// the infinitive and the participle; and a participle without ge- needs one (betalen → betaald).
    /// </summary>
    private static void ValidatePrefix(Verb verb, string at, List<string> errors)
    {
        var main = KofschipRule.MainInfinitive(verb);
        var participle = verb.IsSeparable && verb.Participle.StartsWith(verb.SeparablePrefix!, StringComparison.Ordinal)
            ? verb.Participle[verb.SeparablePrefix!.Length..]
            : verb.Participle;
        if (verb.InseparablePrefix is { } prefix)
        {
            if (!KofschipRule.UnstressedPrefixes.Contains(prefix))
            {
                errors.Add($"{at}: unknown prefix '{prefix}' (allowed: {string.Join(", ", KofschipRule.UnstressedPrefixes)}).");
            }
            else if (!main.StartsWith(prefix, StringComparison.Ordinal) || !participle.StartsWith(prefix, StringComparison.Ordinal))
            {
                errors.Add($"{at}: the infinitive and the participle must start with the prefix '{prefix}'.");
            }
        }
        else if (participle.Length > 0 && !participle.StartsWith("ge", StringComparison.Ordinal))
        {
            errors.Add($"{at}: the participle '{verb.Participle}' has no ge-, so the verb needs \"prefix\" (be, ver, ont …).");
        }
    }

    private static void ValidateThemes(ContentStore content, List<string> errors)
    {
        const string file = "themes.json";
        foreach (var duplicate in content.Themes.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            errors.Add($"{file}: '{duplicate.Key}': id is used {duplicate.Count()} times.");
        }

        foreach (var theme in content.Themes)
        {
            var count = content.Verbs.Count(v => v.Themes.Contains(theme.Id));
            if (count < MinVerbsPerTheme)
            {
                errors.Add($"{file}: '{theme.Id}': only {count} verbs, at least {MinVerbsPerTheme} are needed.");
            }

            foreach (var language in EnabledLanguages.Prepend("nl").Where(l => !theme.Names.ContainsKey(l)))
            {
                errors.Add($"{file}: '{theme.Id}': no name in '{language}'.");
            }
        }
    }

    private static void ValidateSentences(ContentStore content, List<string> errors)
    {
        foreach (var duplicate in content.Sentences.GroupBy(s => s.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            errors.Add($"sentences: '{duplicate.Key}': id is used {duplicate.Count()} times.");
        }

        foreach (var sentence in content.Sentences)
        {
            var at = $"{content.SourceFiles.GetValueOrDefault(sentence.Id, "sentences")}: '{sentence.Id}'";
            var placeholders = Sentence.Placeholders(sentence.Text);
            if (!placeholders.SequenceEqual(Enumerable.Range(0, sentence.FieldCount)))
            {
                errors.Add($"{at}: the text has fields {{{string.Join("}, {", placeholders)}}} but there are {sentence.FieldCount} answer lists.");
                continue;
            }

            CheckGap(content, at, sentence.VerbId, sentence.Tense, sentence.Subject, sentence.Answers, errors);

            // "Why?" names the auxiliary: for a verb with hebben and zijn and a participle gap, the sentence
            // must show which one it uses (second review §5).
            if (content.FindVerb(sentence.VerbId) is { Auxiliaries.Count: > 1 } verb
                && sentence.FieldCount == 1 && sentence.Answers[0].Count > 0
                && DistractorBuilder.RoleOf(verb, sentence.Tense, sentence.Subject, sentence.Answers[0][0]) == GapRole.Participle
                && sentence.AuxiliaryInText(verb) is null)
            {
                errors.Add($"{at}: '{verb.Id}' takes hebben and zijn, so the sentence must contain exactly one of them.");
            }
        }
    }

    private static void ValidateTexts(ContentStore content, List<string> errors)
    {
        foreach (var duplicate in content.Texts.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            errors.Add($"texts: '{duplicate.Key}': id is used {duplicate.Count()} times.");
        }

        var themeIds = content.Themes.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var text in content.Texts)
        {
            var at = $"{content.SourceFiles.GetValueOrDefault(text.Id, "texts")}: '{text.Id}'";
            if (!themeIds.Contains(text.Theme))
            {
                errors.Add($"{at}: unknown theme '{text.Theme}'.");
            }

            var placeholders = Sentence.Placeholders(text.Text);
            if (!placeholders.SequenceEqual(Enumerable.Range(0, text.FieldCount)))
            {
                errors.Add($"{at}: the text has {placeholders.Count} fields but the gaps have {text.FieldCount} answers.");
                continue;
            }

            foreach (var (gap, index) in text.Gaps.Select((g, i) => (g, i)))
            {
                CheckGap(content, $"{at} gap {index + 1}", gap.VerbId, gap.Tense, gap.Subject, gap.Answers, errors);
            }
        }
    }

    /// <summary>
    /// Every answer must be a form FormBuilder builds for this verb, tense and subject (with any allowed
    /// auxiliary). One field may hold one word of the phrase or the whole phrase; n fields hold the n words.
    /// </summary>
    private static void CheckGap(
        ContentStore content, string at, string verbId, Tense tense, Subject subject,
        IReadOnlyList<IReadOnlyList<string>> answers, List<string> errors)
    {
        var verb = content.FindVerb(verbId);
        if (verb is null)
        {
            errors.Add($"{at}: unknown verb '{verbId}'.");
            return;
        }

        if (answers.Count == 0 || answers.Any(a => a.Count == 0 || a.Any(string.IsNullOrWhiteSpace)))
        {
            errors.Add($"{at}: empty answer.");
            return;
        }

        var phrases = FormBuilder.BuildAll(verb, tense, subject);
        for (var field = 0; field < answers.Count; field++)
        {
            foreach (var answer in answers[field])
            {
                var ok = answers.Count == 1
                    ? phrases.Any(p => p.Parts.Any(part => part.Accepts(answer)) || p.Display == answer)
                    : phrases.Any(p => p.Parts.Count == answers.Count && p.Parts[field].Accepts(answer));
                if (!ok)
                {
                    var expected = string.Join(" / ", phrases.Select(p => p.Display));
                    errors.Add($"{at}: answer '{answer}' does not match the reference for {verbId}, {tense.ToString().ToLowerInvariant()}, {SubjectName(subject)}: expected {expected}.");
                }
            }
        }
    }

    private static void ValidateUitleg(ContentStore content, List<string> errors)
    {
        foreach (var section in content.Uitleg)
        {
            foreach (var language in EnabledLanguages)
            {
                var file = $"uitleg/{language}/{section.Slug}.md";
                var translation = content.UitlegTranslations.FirstOrDefault(t => t.Slug == section.Slug && t.Language == language);
                if (translation is null)
                {
                    errors.Add($"{file}: '{section.Slug}': translation is missing.");
                }
                else if (translation.SourceVersion != section.Version)
                {
                    errors.Add($"{file}: '{section.Slug}': made from Dutch version {translation.SourceVersion}, current version is {section.Version}; update the translation.");
                }
                else if (!Anchors(translation.Markdown).SequenceEqual(Anchors(section.Markdown)))
                {
                    errors.Add($"{file}: '{section.Slug}': anchors differ from the Dutch text, so \"Why?\" links would break.");
                }

                if (translation is not null)
                {
                    ValidateMarkdownSafety(file, section.Slug, translation.Markdown, errors);
                }
            }

            ValidateMarkdownSafety($"uitleg/nl/{section.Slug}.md", section.Slug, section.Markdown, errors);
        }

        foreach (var orphan in content.UitlegTranslations.Where(t => content.FindUitleg(t.Slug) is null))
        {
            errors.Add($"uitleg/{orphan.Language}/{orphan.Slug}.md: '{orphan.Slug}': there is no Dutch section with this name.");
        }
    }

    private static void ValidateFeedback(ContentStore content, List<string> errors)
    {
        foreach (var error in Enum.GetValues<ErrorType>())
        {
            var key = FeedbackTexts.Key(error);
            if (!content.Feedback.Templates.TryGetValue(key, out var byLanguage))
            {
                errors.Add($"feedback.json: '{key}': explanation is missing.");
                continue;
            }

            foreach (var language in EnabledLanguages.Prepend("nl").Where(l => !byLanguage.ContainsKey(l)))
            {
                errors.Add($"feedback.json: '{key}': no text in '{language}'.");
            }
        }
    }

    /// <summary>
    /// Links allowed in content: this site (<c>/…</c>, <c>#…</c>) or <c>https://</c>.
    /// The theory page's renderer applies the same rule.
    /// </summary>
    public static bool IsSafeLink(string? url) =>
        url is not null
        && (url.StartsWith('#')
            || (url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal))
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        && !url.Any(char.IsControl);

    /// <summary>
    /// Theory Markdown becomes HTML on the site: only {#id} attribute blocks and safe links are allowed
    /// (no onclick=…, no javascript: links), so a careless translation cannot add scripts.
    /// </summary>
    private static void ValidateMarkdownSafety(string file, string slug, string markdown, List<string> errors)
    {
        foreach (var block in AttributeBlockRegex().Matches(markdown).Select(m => m.Value).Where(b => !AnchorRegex().IsMatch(b) || b.Length != AnchorRegex().Match(b).Length))
        {
            errors.Add($"{file}: '{slug}': attribute block {block} is not allowed; only {{#anchor}}.");
        }

        foreach (var url in LinkRegex().Matches(markdown).Select(m => m.Groups[1].Value).Where(u => !IsSafeLink(u)))
        {
            errors.Add($"{file}: '{slug}': link '{url}' is not allowed; use /…, #… or https://….");
        }

        foreach (Match autolink in AutolinkRegex().Matches(markdown))
        {
            errors.Add($"{file}: '{slug}': automatic link {autolink.Value} is not allowed; write [text](https://…).");
        }
    }

    private static IReadOnlyList<string> Anchors(string markdown) =>
        AnchorRegex().Matches(markdown).Select(m => m.Value).ToList();

    private static string SubjectName(Subject subject) =>
        subject.Person.ToString().ToLowerInvariant() + (subject.Inverted ? " (inverted)" : string.Empty);

    [GeneratedRegex(@"\{#[\w-]+\}")]
    private static partial Regex AnchorRegex();

    [GeneratedRegex(@"\{[^}\n]*\}")]
    private static partial Regex AttributeBlockRegex();

    [GeneratedRegex(@"\]\(\s*<?([^)\s>]*)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"<[A-Za-z][A-Za-z0-9+.-]*:[^>\s]*>")]
    private static partial Regex AutolinkRegex();
}
