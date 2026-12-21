using Bunit;
using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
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

    public Task<ProgressLoad> LoadAsync() => Task.FromResult(new ProgressLoad(LoadStatus.Loaded, Saved));

    public Task<bool> SaveAsync(ProgressSnapshot snapshot)
    {
        Saved = snapshot;
        Saves++;
        return Task.FromResult(true);
    }
}

/// <summary>Remembers the addresses a page wrote, instead of calling the browser.</summary>
internal sealed class RecordingAddressBar() : AddressBar(null!, Microsoft.Extensions.Logging.Abstractions.NullLogger<AddressBar>.Instance)
{
    public List<string> Urls { get; } = [];

    public string? Last => Urls.LastOrDefault();

    public override Task ReplaceAsync(string url)
    {
        Urls.Add(url);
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
    /// <summary>
    /// A second click that arrives before the browser has the new screen. Blazor Server still runs the
    /// old button's handler then; bUnit drops old handlers at once, so the page method is called directly.
    /// </summary>
    public static Task SecondClick<T>(Bunit.IRenderedComponent<T> cut, string method)
        where T : Microsoft.AspNetCore.Components.IComponent
    {
        var info = typeof(T).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"{typeof(T).Name}.{method} not found");
        return cut.InvokeAsync(async () =>
        {
            if (info.Invoke(cut.Instance, null) is Task task)
            {
                await task;
            }
        });
    }

    public static readonly ContentStore Store = ContentStore.Load();

    /// <summary>Exercise timing for this test (can be changed after services were built).</summary>
    public static ExerciseOptions Timing(this BunitContext context) =>
        context.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExerciseOptions>>().Value;

    /// <summary>The Kiezen series a page with this URL builds (same seed → same questions).</summary>
    public static IReadOnlyList<KiezenQuestion> KiezenSeries(string uri)
    {
        var request = VerbSetRequest.Parse(QueryReader.From(uri));
        var set = VerbSetPicker.Pick(Store.Verbs, request);
        return KiezenGenerator.Generate(set.Verbs, Store.Sentences, new Random(request.Seed!.Value));
    }

    /// <summary>Correct answer of the question the page shows now ("3 / 10 …").</summary>
    public static string CorrectNow(this IRenderedComponent<Werkwoorden.Web.Components.Pages.Kiezen> cut, IReadOnlyList<KiezenQuestion> series)
    {
        var count = cut.Find(".exercise-count").TextContent.Trim();
        return series[int.Parse(count[..count.IndexOf(' ', StringComparison.Ordinal)], System.Globalization.CultureInfo.InvariantCulture) - 1].Correct;
    }

    /// <summary>Accepted answers of a field in the (only) text of a theme.</summary>
    public static IReadOnlyList<string> TextAnswers(string theme, int field) =>
        Store.Texts.Single(t => t.Theme == theme).AnswersOf(field);

    /// <summary>Registers everything the pages need; returns the in-memory progress store.</summary>
    public static InMemoryProgressStore AddWerkwoorden(this BunitContext context, string? uri = null)
    {
        var progress = new InMemoryProgressStore();
        context.Services.AddLocalization(o => o.ResourcesPath = "Resources");
        context.Services.AddSingleton(Store);
        context.Services.AddScoped<LanguageSettings>();
        context.Services.AddScoped<BrowserStorage>();
        // An instance, so the container does not dispose it (it only implements IAsyncDisposable).
        var address = new RecordingAddressBar();
        context.Services.AddSingleton(address);
        context.Services.AddSingleton<AddressBar>(address);
        context.Services.AddSingleton(TimeProvider.System);
        context.Services.AddSingleton<IProgressStore>(progress);
        context.Services.AddScoped<ProgressService>();
        context.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ExerciseOptions { SearchDelayMs = 0 }));
        context.Services.AddSingleton<IContentReportStore>(new InMemoryReportStore());
        context.Services.AddSingleton<DailyReportLimit>();
        context.Services.AddScoped<ReportLimits>();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        if (uri is not null)
        {
            context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo(uri);
        }

        return progress;
    }
}
