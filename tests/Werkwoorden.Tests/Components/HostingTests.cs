using Bunit;
using Werkwoorden.Web;
using Werkwoorden.Web.Components.Shared;
using Werkwoorden.Web.Services;

namespace Werkwoorden.Tests.Components;

public class ReportLimitsTests
{
    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now += by;
    }

    [Fact]
    public void Five_reports_per_ten_minutes_and_one_per_task()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-12-14T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        var limits = new ReportLimits(new DailyReportLimit(), clock);

        Assert.True(limits.TryTake("s-1"));
        Assert.False(limits.TryTake("s-1"));
        for (var i = 2; i <= 5; i++)
        {
            Assert.True(limits.TryTake($"s-{i}"));
        }

        Assert.False(limits.TryTake("s-6"));
        clock.Advance(ReportLimits.Window);
        Assert.True(limits.TryTake("s-6"));
    }

    [Fact]
    public void The_daily_limit_is_shared_and_resets_the_next_day()
    {
        var daily = new DailyReportLimit();
        var day = DateTimeOffset.Parse("2026-12-14T23:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        for (var i = 0; i < DailyReportLimit.PerDay; i++)
        {
            Assert.True(daily.TryTake(day));
        }

        Assert.False(daily.TryTake(day));
        Assert.True(daily.TryTake(day.AddHours(2)));
    }
}

public class DatabasePathTests
{
    // Paths are built with Path.* and compared as parsed values, so the tests hold on Windows too
    // (drive letters, backslashes, and quotes around a path with spaces such as "C:\Users\Markov Kostiantyn").

    [Fact]
    public void A_relative_path_is_taken_from_the_app_folder()
    {
        var root = Path.GetTempPath();

        var connection = ServiceRegistration.SqliteConnection("Data Source=werkwoorden.db", root);

        Assert.Equal(Path.Combine(root, "werkwoorden.db"), new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connection).DataSource);
    }

    [Fact]
    public void A_relative_folder_inside_the_app_is_created()
    {
        var root = Directory.CreateTempSubdirectory("werkwoorden-app-").FullName;

        var connection = ServiceRegistration.SqliteConnection("Data Source=App_Data/werkwoorden.db", root);

        Assert.True(Directory.Exists(Path.Combine(root, "App_Data")));
        Assert.Equal(Path.Combine(root, "App_Data", "werkwoorden.db"), new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connection).DataSource);
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void A_missing_folder_stops_the_start()
    {
        var missing = Path.Combine(Path.GetTempPath(), "no-such-volume-" + Guid.NewGuid().ToString("N"));

        var ex = Assert.Throws<InvalidOperationException>(() =>
            ServiceRegistration.SqliteConnection($"Data Source={Path.Combine(missing, "werkwoorden.db")}", Path.GetTempPath()));

        Assert.Contains(missing, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void In_memory_databases_are_left_alone() =>
        Assert.Equal("Data Source=:memory:", ServiceRegistration.SqliteConnection("Data Source=:memory:", "/app"));
}

public class LinkedTextTests : BunitContext
{
    public LinkedTextTests() => this.AddWerkwoorden();

    [Fact]
    public void Text_is_encoded_and_only_the_links_are_markup()
    {
        var cut = Render<LinkedText>(p => p
            .Add(x => x.Format, "Icons <b>&</b> {0}, license {1}.")
            .Add(x => x.Links, [("OpenMoji", "https://openmoji.org"), ("CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/")]));

        Assert.Equal(2, cut.FindAll("a").Count);
        Assert.Empty(cut.FindAll("b"));
        Assert.Equal("Icons <b>&</b> OpenMoji, license CC BY-SA 4.0.", cut.Nodes.Select(n => n.TextContent).Aggregate(string.Concat));
    }
}
