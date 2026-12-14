namespace Werkwoorden.Domain.Reports;

/// <summary>A learner's report that a task (sentence, text, verb) contains a mistake.</summary>
public sealed class ContentReport
{
    public const int MaxCommentLength = 1000;

    public int Id { get; set; }

    /// <summary>Id of the task: a sentence id (s-0012, ex-lopen) or a text id (t-eten-1).</summary>
    public required string ItemId { get; set; }

    public string? Comment { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Empty for guests; set for accounts in v2.</summary>
    public string? UserId { get; set; }
}

public interface IContentReportStore
{
    Task AddAsync(ContentReport report, CancellationToken cancellationToken = default);
}
