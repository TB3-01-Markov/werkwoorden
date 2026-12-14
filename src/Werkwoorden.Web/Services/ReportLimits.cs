namespace Werkwoorden.Web.Services;

/// <summary>
/// Limits "Report a mistake" so a script that drives a circuit cannot fill the database (review S-02).
/// Blazor events arrive over one WebSocket, so HTTP rate limiting does not see them.
/// </summary>
public sealed class ReportLimits(DailyReportLimit daily, TimeProvider clock)
{
    public const int PerVisit = 5;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly Queue<DateTimeOffset> _recent = new();
    private readonly HashSet<string> _reportedItems = new(StringComparer.Ordinal);

    /// <summary>
    /// True when this report may be saved: at most <see cref="PerVisit"/> per <see cref="Window"/>
    /// in one visit (circuit), one per task, and the site-wide daily limit.
    /// </summary>
    public bool TryTake(string itemId)
    {
        var now = clock.GetUtcNow();
        while (_recent.Count > 0 && now - _recent.Peek() >= Window)
        {
            _recent.Dequeue();
        }

        if (_recent.Count >= PerVisit || _reportedItems.Contains(itemId) || !daily.TryTake(now))
        {
            return false;
        }

        _recent.Enqueue(now);
        _reportedItems.Add(itemId);
        return true;
    }
}

/// <summary>Site-wide limit of reports per day (UTC), shared by all visitors.</summary>
public sealed class DailyReportLimit
{
    public const int PerDay = 500;

    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _count;

    public bool TryTake(DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(now.UtcDateTime);
        lock (_lock)
        {
            if (day != _day)
            {
                _day = day;
                _count = 0;
            }

            if (_count >= PerDay)
            {
                return false;
            }

            _count++;
            return true;
        }
    }
}
