using Werkwoorden.Domain.Exercises;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content;

/// <summary>
/// The raw content as read from <c>Data/</c>. <see cref="ContentStore"/> is built from one of these;
/// tests can change a copy (<c>data with { … }</c>) and build a store from it.
/// </summary>
public sealed record ContentData
{
    public string DataDirectory { get; init; } = string.Empty;

    /// <summary>Verbs ordered by frequency rank.</summary>
    public IReadOnlyList<Verb> Verbs { get; init; } = [];

    public IReadOnlyList<Theme> Themes { get; init; } = [];

    /// <summary>Verb translations: language → verb id → text.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Translations { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    public IReadOnlyList<Sentence> Sentences { get; init; } = [];

    public IReadOnlyList<InvullenText> Texts { get; init; } = [];

    /// <summary>File of each sentence and text, for error messages.</summary>
    public IReadOnlyDictionary<string, string> SourceFiles { get; init; } = new Dictionary<string, string>();

    /// <summary>"Why?" templates: mistake type → language → text.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Feedback { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    public IReadOnlyList<UitlegSection> Uitleg { get; init; } = [];

    public IReadOnlyList<UitlegTranslation> UitlegTranslations { get; init; } = [];
}
