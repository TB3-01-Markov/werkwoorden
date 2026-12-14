using Bunit;
using Kofschip.Domain.Progress;
using Kofschip.Web.Components.Shared;
using Kofschip.Web.Progress;
using Kofschip.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Kofschip.Tests.Components;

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
        _progress = this.AddKofschip();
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
