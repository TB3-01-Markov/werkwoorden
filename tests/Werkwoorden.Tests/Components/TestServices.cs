using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Reports;
using Werkwoorden.Web.Progress;
using Werkwoorden.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Werkwoorden.Tests.Components;

/// <summary>Progress kept in memory for component tests.</summary>
internal sealed class InMemoryProgressStore : IProgressStore
{
    public ProgressSnapshot Saved { get; private set; } = new();

    public int Saves { get; private set; }

    public Task<ProgressSnapshot> LoadAsync() => Task.FromResult(Saved);

    public Task SaveAsync(ProgressSnapshot snapshot)
    {
        Saved = snapshot;
        Saves++;
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        Saved = new ProgressSnapshot();
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryReportStore : IContentReportStore
{
    public List<ContentReport> Reports { get; } = [];

    public Task AddAsync(ContentReport report, CancellationToken cancellationToken = default)
    {
        Reports.Add(report);
        return Task.CompletedTask;
    }
}

internal static class TestServices
{
    private static readonly ContentStore Store = ContentStore.Load();

    /// <summary>Registers everything the pages need; returns the in-memory progress store.</summary>
    public static InMemoryProgressStore AddWerkwoorden(this BunitContext context, string? uri = null)
    {
        var progress = new InMemoryProgressStore();
        context.Services.AddLocalization(o => o.ResourcesPath = "Resources");
        context.Services.AddSingleton(Store);
        context.Services.AddScoped<LanguageSettings>();
        context.Services.AddScoped<BrowserStorage>();
        context.Services.AddSingleton(TimeProvider.System);
        context.Services.AddSingleton<IProgressStore>(progress);
        context.Services.AddScoped<ProgressService>();
        context.Services.AddSingleton<IContentReportStore>(new InMemoryReportStore());
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        if (uri is not null)
        {
            context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo(uri);
        }

        return progress;
    }
}
