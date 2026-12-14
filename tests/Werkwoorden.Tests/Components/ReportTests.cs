using Bunit;
using Werkwoorden.Domain.Reports;
using Werkwoorden.Infrastructure;
using Werkwoorden.Infrastructure.Reports;
using Werkwoorden.Web.Components.Pages;
using Werkwoorden.Web.Components.Shared;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

public class ReportTests : BunitContext
{
    public ReportTests()
    {
        this.AddWerkwoorden("/kiezen?thema=eten&seed=2");
    }

    private InMemoryReportStore Store => (InMemoryReportStore)Services.GetRequiredService<IContentReportStore>();

    [Fact]
    public void Report_with_comment_is_saved_with_the_task_id_and_thanks()
    {
        var cut = Render<ReportMistake>(p => p.Add(r => r.ItemId, "s-0042"));

        cut.Find(".report-open").Click();
        cut.Find("textarea").Change("liep is wrong here");
        cut.Find("form").Submit();

        var report = Assert.Single(Store.Reports);
        Assert.Equal("s-0042", report.ItemId);
        Assert.Equal("liep is wrong here", report.Comment);
        Assert.NotNull(cut.Find(".report-thanks"));
    }

    [Fact]
    public void Comment_is_optional()
    {
        var cut = Render<ReportMistake>(p => p.Add(r => r.ItemId, "t-eten-1"));

        cut.Find(".report-open").Click();
        cut.Find("form").Submit();

        Assert.Null(Assert.Single(Store.Reports).Comment);
    }

    [Fact]
    public void Every_kiezen_question_and_invullen_text_has_the_button()
    {
        Assert.NotNull(Render<Kiezen>().Find(".report-open"));
        Assert.NotNull(Render<Invullen>().Find(".report-open"));
    }
}

public class EfContentReportStoreTests
{
    [Fact]
    public async Task Report_is_stored_in_sqlite_after_migrations()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<WerkwoordenDbContext>().UseSqlite(connection).Options;
        await using (var db = new WerkwoordenDbContext(options))
        {
            await db.Database.MigrateAsync();
        }

        var store = new EfContentReportStore(new Factory(options));
        await store.AddAsync(new ContentReport { ItemId = "s-0001", Comment = "test", CreatedAt = DateTimeOffset.UnixEpoch });

        await using var check = new WerkwoordenDbContext(options);
        var saved = await check.ContentReports.SingleAsync();
        Assert.Equal("s-0001", saved.ItemId);
        Assert.Null(saved.UserId);
    }

    private sealed class Factory(DbContextOptions<WerkwoordenDbContext> options) : IDbContextFactory<WerkwoordenDbContext>
    {
        public WerkwoordenDbContext CreateDbContext() => new(options);
    }
}
