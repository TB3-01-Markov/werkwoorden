using Bunit;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Web.Components.Shared;
using Werkwoorden.Web.Progress;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Werkwoorden.Tests.Components;

/// <summary>localStorage replacement for tests: a dictionary that survives "reloads".</summary>
internal sealed class FakeBrowserStorage() : BrowserStorage(null!, Microsoft.Extensions.Logging.Abstractions.NullLogger<BrowserStorage>.Instance)
{
    public Dictionary<string, string> Items { get; } = [];

    /// <summary>Simulates a value that exists but cannot be read (e.g. a broken connection).</summary>
    public bool FailReads { get; set; }

    public override Task<StorageRead> ReadLargeAsync(string key) => Task.FromResult(
        FailReads ? new StorageRead(StorageStatus.Failed, null)
        : Items.TryGetValue(key, out var value) ? new StorageRead(StorageStatus.Found, value)
        : new StorageRead(StorageStatus.Missing, null));

    public override Task<string?> GetAsync(string key) => Task.FromResult(Items.GetValueOrDefault(key));

    /// <summary>Simulates a full or blocked storage.</summary>
    public bool FailWrites { get; set; }

    public override Task<bool> SetAsync(string key, string value)
    {
        if (FailWrites)
        {
            return Task.FromResult(false);
        }

        Items[key] = value;
        return Task.FromResult(true);
    }

    public override Task RemoveAsync(string key)
    {
        Items.Remove(key);
        return Task.CompletedTask;
    }
}

public class BrowserProgressStoreTests
{
    internal static BrowserProgressStore Store(BrowserStorage storage) =>
        new(storage, Microsoft.Extensions.Logging.Abstractions.NullLogger<BrowserProgressStore>.Instance);

    [Fact]
    public async Task Two_tabs_do_not_overwrite_each_other()
    {
        var storage = new FakeBrowserStorage();   // one localStorage, two circuits
        var tabA = new ProgressService(Store(storage), TimeProvider.System);
        var tabB = new ProgressService(Store(storage), TimeProvider.System);
        await tabA.EnsureLoadedAsync();
        await tabB.EnsureLoadedAsync();

        await tabA.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);
        await tabA.RecordAnswerAsync("gaan", Modes.Kiezen, "s-2", correct: false, basePoints: 1);
        await tabB.RecordAnswerAsync("zijn", Modes.Invullen, "t#0", correct: true, basePoints: 2);
        await tabA.RecordAnswerAsync("lopen", Modes.Kiezen, "s-3", correct: true, basePoints: 1);

        var fresh = new ProgressService(Store(storage), TimeProvider.System);
        await fresh.EnsureLoadedAsync();
        Assert.Equal(4, fresh.Snapshot.Points);
        Assert.Equal(["gaan", "lopen", "zijn"], fresh.Snapshot.Verbs.Keys.Order());
        Assert.Equal(["gaan"], fresh.Snapshot.Mistakes.Select(m => m.VerbId));
    }

    [Fact]
    public async Task A_reset_in_another_tab_is_respected()
    {
        var storage = new FakeBrowserStorage();
        var tabA = new ProgressService(Store(storage), TimeProvider.System);
        var tabB = new ProgressService(Store(storage), TimeProvider.System);
        await tabA.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 5);
        await tabB.EnsureLoadedAsync();

        await tabA.ResetAsync();
        await tabB.RecordAnswerAsync("gaan", Modes.Kiezen, "s-2", correct: true, basePoints: 1);

        Assert.Equal(1, tabB.Snapshot.Points);
    }

    /// <summary>Second review N-01: after a reset the revision must not start again from 0.</summary>
    [Fact]
    public async Task A_reset_cannot_be_undone_by_a_tab_that_read_an_old_revision()
    {
        var storage = new FakeBrowserStorage();
        var tabA = new ProgressService(Store(storage), TimeProvider.System);
        await tabA.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);   // revision 1
        var tabB = new ProgressService(Store(storage), TimeProvider.System);
        await tabB.EnsureLoadedAsync();                                                              // B read revision 1
        await tabA.RecordAnswerAsync("lopen", Modes.Kiezen, "s-2", correct: true, basePoints: 1);   // revision 2

        await tabA.ResetAsync();
        await tabA.RecordAnswerAsync("zien", Modes.Kiezen, "s-3", correct: true, basePoints: 1);
        await tabB.RecordAnswerAsync("doen", Modes.Kiezen, "s-4", correct: true, basePoints: 1);

        var fresh = new ProgressService(Store(storage), TimeProvider.System);
        await fresh.EnsureLoadedAsync();
        Assert.Equal(["doen", "zien"], fresh.Snapshot.Verbs.Keys.Order());
        Assert.Equal(2, fresh.Snapshot.Points);
    }

    [Fact]
    public async Task Progress_from_a_newer_version_is_kept_read_only()
    {
        var storage = new FakeBrowserStorage();
        const string newer = "{\"version\":2,\"points\":500}";
        storage.Items[BrowserProgressStore.Key] = newer;
        var service = new ProgressService(Store(storage), TimeProvider.System);

        await service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);

        Assert.False(service.IsAvailable);
        Assert.Equal(newer, storage.Items[BrowserProgressStore.Key]);
    }

    [Fact]
    public async Task A_mistake_without_a_field_does_not_wipe_the_rest()
    {
        var storage = new FakeBrowserStorage();
        storage.Items[BrowserProgressStore.Key] = "{\"version\":1,\"points\":500,\"mistakes\":[{\"verbId\":\"lopen\"},{\"verbId\":\"gaan\",\"mode\":\"kiezen\"}]}";

        var load = await Store(storage).LoadAsync();

        Assert.Equal(LoadStatus.Loaded, load.Status);
        Assert.Equal(500, load.Snapshot.Points);
        Assert.Equal(["gaan"], load.Snapshot.Mistakes.Select(m => m.VerbId));
    }

    [Fact]
    public async Task Broken_json_is_copied_before_a_fresh_start()
    {
        var storage = new FakeBrowserStorage();
        storage.Items[BrowserProgressStore.Key] = "{\"version\":1,\"points\":";

        var load = await Store(storage).LoadAsync();

        Assert.Equal(LoadStatus.Empty, load.Status);
        Assert.Equal("{\"version\":1,\"points\":", storage.Items[BrowserProgressStore.BackupKey]);
    }

    [Fact]
    public async Task Answers_given_while_storage_refuses_writes_are_kept_for_the_next_save()
    {
        var storage = new FakeBrowserStorage();
        var tab = new ProgressService(Store(storage), TimeProvider.System);
        var other = new ProgressService(Store(storage), TimeProvider.System);
        await tab.EnsureLoadedAsync();

        storage.FailWrites = true;
        await tab.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);
        storage.FailWrites = false;
        await other.RecordAnswerAsync("gaan", Modes.Kiezen, "s-2", correct: true, basePoints: 1);   // another tab saves
        await tab.RecordAnswerAsync("zien", Modes.Kiezen, "s-3", correct: true, basePoints: 1);

        var fresh = new ProgressService(Store(storage), TimeProvider.System);
        await fresh.EnsureLoadedAsync();
        Assert.Equal(["gaan", "lopen", "zien"], fresh.Snapshot.Verbs.Keys.Order());
        Assert.Equal(3, fresh.Snapshot.Points);
    }

    [Fact]
    public async Task Unreadable_progress_is_never_overwritten()
    {
        var storage = new FakeBrowserStorage { FailReads = true };
        storage.Items[BrowserProgressStore.Key] = "{\"version\":1,\"points\":500}";
        var service = new ProgressService(Store(storage), TimeProvider.System);

        await service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);

        Assert.False(service.IsAvailable);
        Assert.Equal("{\"version\":1,\"points\":500}", storage.Items[BrowserProgressStore.Key]);
    }

    [Theory]
    [InlineData("{\"version\":1,\"verbs\":{\"lopen\":null}}")]
    [InlineData("{\"version\":1,\"verbs\":{\"lopen\":{\"modesInStreak\":null}}}")]
    [InlineData("{\"version\":1,\"verbs\":null,\"mistakes\":[null,{\"verbId\":null}]}")]
    [InlineData("{\"version\":-3,\"points\":-10,\"mistakes\":null}")]
    public async Task Valid_json_with_nulls_does_not_break_answers(string json)
    {
        var storage = new FakeBrowserStorage();
        storage.Items[BrowserProgressStore.Key] = json;
        var service = new ProgressService(Store(storage), TimeProvider.System);

        await service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: false, basePoints: 1);
        await service.RecordAnswerAsync("lopen", Modes.Invullen, "t#0", correct: true, basePoints: 2);

        Assert.True(service.Snapshot.Points >= 0);
        Assert.False(service.IsMastered("gaan"));
    }

    [Fact]
    public async Task Heavy_use_stays_small()
    {
        var storage = new FakeBrowserStorage();
        var service = new ProgressService(Store(storage), TimeProvider.System);
        var store = Werkwoorden.Content.ContentStore.Load();

        // Every verb answered, every sentence and text field wrong once, every card "didn't know".
        foreach (var verb in store.Verbs)
        {
            await service.RecordSelfCheckAsync(verb.Id, knew: false);
            await service.RecordAnswerAsync(verb.Id, Modes.Kiezen, "ex-" + verb.Id, correct: true, basePoints: 1);
        }

        foreach (var sentence in store.Sentences)
        {
            await service.RecordAnswerAsync(sentence.VerbId, Modes.Kiezen, sentence.Id, correct: false, basePoints: 1);
        }

        foreach (var text in store.Texts)
        {
            await service.RecordAnswersAsync(Modes.Invullen,
                text.Gaps.Select(g => new Answer(g.VerbId, $"{text.Id}#{g.FirstField}", false, 2)), 0);
        }

        var size = storage.Items[BrowserProgressStore.Key].Length;
        Assert.Equal(ProgressSnapshot.MaxMistakes, service.Snapshot.Mistakes.Count);
        Assert.True(size < 64 * 1024, $"stored progress is {size} characters");
    }

    [Fact]
    public async Task Progress_survives_a_reload()
    {
        var storage = new FakeBrowserStorage();
        var first = new ProgressService(Store(storage), TimeProvider.System);
        await first.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);
        await first.RecordAnswerAsync("gaan", Modes.Kiezen, "s-2", correct: false, basePoints: 1);

        var afterReload = new ProgressService(Store(storage), TimeProvider.System);
        await afterReload.EnsureLoadedAsync();

        Assert.Equal(1, afterReload.Snapshot.Points);
        Assert.Equal("gaan", Assert.Single(afterReload.Snapshot.Mistakes).VerbId);
    }

    [Fact]
    public async Task Broken_or_newer_data_starts_fresh()
    {
        var storage = new FakeBrowserStorage();
        storage.Items[BrowserProgressStore.Key] = "{not json";
        Assert.Equal(0, (await Store(storage).LoadAsync()).Snapshot.Points);

        storage.Items[BrowserProgressStore.Key] = "{\"version\":99,\"points\":5}";
        Assert.Equal(0, (await Store(storage).LoadAsync()).Snapshot.Points);
    }

    [Fact]
    public async Task Reset_removes_everything()
    {
        var storage = new FakeBrowserStorage();
        var service = new ProgressService(Store(storage), TimeProvider.System);
        await service.RecordAnswerAsync("lopen", Modes.Kiezen, "s-1", correct: true, basePoints: 1);

        await service.ResetAsync();

        // An empty snapshot with a higher revision, so other tabs see that something changed (N-01).
        var stored = await Store(storage).LoadAsync();
        Assert.Equal(0, stored.Snapshot.Points);
        Assert.Empty(stored.Snapshot.Verbs);
        Assert.Equal(2, stored.Snapshot.Revision);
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

        public Task<ProgressLoad> LoadAsync()
        {
            Loads++;
            // Every load returns its own copy, like reading localStorage again.
            return Gate.Task.ContinueWith(t => new ProgressLoad(LoadStatus.Loaded, new ProgressSnapshot { Points = t.Result.Points }), TaskScheduler.Default);
        }

        public Task<bool> SaveAsync(ProgressSnapshot snapshot)
        {
            Saved = snapshot;
            return Task.FromResult(true);
        }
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

        // One shared load for page and header, plus the re-read before saving (other tabs).
        Assert.Equal(2, store.Loads);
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
