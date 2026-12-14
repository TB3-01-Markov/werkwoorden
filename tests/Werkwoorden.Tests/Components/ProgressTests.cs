using Bunit;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Web.Components.Shared;
using Werkwoorden.Web.Progress;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Werkwoorden.Tests.Components;

/// <summary>localStorage replacement for tests: a dictionary that survives "reloads".</summary>
internal sealed class FakeBrowserStorage() : BrowserStorage(null!)
{
    public Dictionary<string, string> Items { get; } = [];

    public override Task<string?> GetAsync(string key) => Task.FromResult(Items.GetValueOrDefault(key));

    public override Task SetAsync(string key, string value)
    {
        Items[key] = value;
        return Task.CompletedTask;
    }

    public override Task RemoveAsync(string key)
    {
        Items.Remove(key);
        return Task.CompletedTask;
    }
}

public class BrowserProgressStoreTests
{
    [Fact]
    public async Task Progress_survives_a_reload()
    {
        var storage = new FakeBrowserStorage();
        var first = new ProgressService(new BrowserProgressStore(storage), TimeProvider.System);
        await first.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);
        await first.RecordAnswerAsync("gaan", Modes.Kiezen, "s-2", correct: false, basePoints: 1);

        var afterReload = new ProgressService(new BrowserProgressStore(storage), TimeProvider.System);
        await afterReload.EnsureLoadedAsync();

        Assert.Equal(1, afterReload.Snapshot.Points);
        Assert.Equal("gaan", Assert.Single(afterReload.Snapshot.Mistakes).VerbId);
    }

    [Fact]
    public async Task Broken_or_newer_data_starts_fresh()
    {
        var storage = new FakeBrowserStorage();
        storage.Items[BrowserProgressStore.Key] = "{not json";
        Assert.Equal(0, (await new BrowserProgressStore(storage).LoadAsync()).Points);

        storage.Items[BrowserProgressStore.Key] = "{\"version\":99,\"points\":5}";
        Assert.Equal(0, (await new BrowserProgressStore(storage).LoadAsync()).Points);
    }

    [Fact]
    public async Task Reset_removes_everything()
    {
        var storage = new FakeBrowserStorage();
        var service = new ProgressService(new BrowserProgressStore(storage), TimeProvider.System);
        await service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);

        await service.ResetAsync();

        Assert.False(storage.Items.ContainsKey(BrowserProgressStore.Key));
        Assert.Equal(0, service.Snapshot.Points);
    }
}

public class ProgressPanelTests : BunitContext
{
    private readonly InMemoryProgressStore _progress;

    public ProgressPanelTests()
    {
        _progress = this.AddWerkwoorden();
        _progress.SaveAsync(new ProgressSnapshot { Points = 42 }).Wait();
    }

    [Fact]
    public void Shows_points_and_the_browser_only_hint()
    {
        var cut = Render<ProgressPanel>();

        cut.WaitForAssertion(() => Assert.Equal("42", cut.Find("#stat-points").TextContent));
        Assert.Contains("only in this browser", cut.Find(".storage-note").TextContent);
    }

    [Fact]
    public void Reset_needs_confirmation()
    {
        var cut = Render<ProgressPanel>();

        cut.Find("#reset").Click();
        cut.Find("#reset-no").Click();
        cut.WaitForAssertion(() => Assert.Equal("42", cut.Find("#stat-points").TextContent));

        cut.Find("#reset").Click();
        cut.Find("#reset-yes").Click();
        Assert.Equal("0", cut.Find("#stat-points").TextContent);
    }

    [Fact]
    public void Header_badge_updates_when_points_change()
    {
        var cut = Render<PointsBadge>();
        cut.WaitForAssertion(() => Assert.Contains("42", cut.Markup));

        var service = Services.GetRequiredService<ProgressService>();
        cut.InvokeAsync(() => service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", true, 1));

        cut.WaitForAssertion(() => Assert.Contains("43", cut.Markup));
    }
}

public class MasteredDisplayTests : BunitContext
{
    public MasteredDisplayTests()
    {
        var progress = this.AddWerkwoorden();
        var snapshot = new ProgressSnapshot();
        snapshot.Verbs["opstaan"] = new VerbStat { Mastered = true };
        snapshot.Verbs["slapen"] = new VerbStat { Mastered = true };
        progress.SaveAsync(snapshot).Wait();
    }

    [Fact]
    public void Reference_shows_a_badge_for_mastered_verbs()
    {
        var cut = Render<Werkwoorden.Web.Components.Pages.Werkwoordenlijst>();

        cut.WaitForAssertion(() =>
        {
            var rows = cut.FindAll("tbody tr").Where(r => r.QuerySelector(".mastered-badge") is not null)
                .Select(r => r.QuerySelector("th a")!.TextContent).ToList();
            Assert.Equal(["slapen", "opstaan"], rows);
        });
    }

    [Fact]
    public void Theme_list_shows_mastered_of_total()
    {
        var cut = Render<Werkwoorden.Web.Components.Pages.Oefenen>();

        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll(".theme-sub"), s => s.TextContent == "8 verbs · mastered 2 of 8"));
    }
}

public class ProgressLoadRaceTests
{
    /// <summary>A store whose first load waits until the test releases it.</summary>
    private sealed class SlowStore : IProgressStore
    {
        public TaskCompletionSource<ProgressSnapshot> Gate { get; } = new();

        public int Loads { get; private set; }

        public ProgressSnapshot? Saved { get; private set; }

        public Task<ProgressSnapshot> LoadAsync()
        {
            Loads++;
            // Every load returns its own copy, like reading localStorage again.
            return Gate.Task.ContinueWith(t => new ProgressSnapshot { Points = t.Result.Points }, TaskScheduler.Default);
        }

        public Task SaveAsync(ProgressSnapshot snapshot)
        {
            Saved = snapshot;
            return Task.CompletedTask;
        }

        public Task ClearAsync() => Task.CompletedTask;
    }

    [Fact]
    public async Task Page_and_header_share_one_load_so_no_answer_is_lost()
    {
        var store = new SlowStore();
        var service = new ProgressService(store, TimeProvider.System);

        var header = service.EnsureLoadedAsync();
        var answer = service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);
        store.Gate.SetResult(new ProgressSnapshot { Points = 10 });
        await Task.WhenAll(header, answer);
        await service.EnsureLoadedAsync();

        Assert.Equal(1, store.Loads);
        Assert.Equal(11, service.Snapshot.Points);
        Assert.Equal(11, store.Saved!.Points);
    }
}

public class ProgressServiceAnswerTests
{
    [Fact]
    public async Task Batch_and_single_answers_follow_the_same_rules()
    {
        var single = new ProgressService(new InMemoryProgressStore(), TimeProvider.System);
        var batch = new ProgressService(new InMemoryProgressStore(), TimeProvider.System);
        Answer[] answers =
        [
            new("lopen", "t#0", true, 2), new("lopen", "t#1", true, 2), new("gaan", "t#2", false, 2),
            new("gaan", "t#3", true, 2), new("zijn", "t#4", true, 2), new("zijn", "t#5", true, 2),
            new("komen", "t#6", true, 2), new("komen", "t#7", true, 2),
        ];

        var singleTotal = 0;
        foreach (var a in answers)
        {
            singleTotal += (await single.RecordAnswerAsync(a.VerbId, "invullen", a.ItemId, a.Correct, a.BasePoints)).Points;
        }

        var batchTotal = await batch.RecordAnswersAsync("invullen", answers, extraPoints: 3);

        Assert.Equal(singleTotal + 3, batchTotal);
        Assert.Equal(single.Snapshot.Points + 3, batch.Snapshot.Points);
        Assert.Equal(single.Snapshot.AnswerStreak, batch.Snapshot.AnswerStreak);
        Assert.Equal(single.Snapshot.Mistakes.Select(m => m.ItemId), batch.Snapshot.Mistakes.Select(m => m.ItemId));
    }
}
