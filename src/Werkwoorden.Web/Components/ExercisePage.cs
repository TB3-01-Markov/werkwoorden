using Microsoft.AspNetCore.Components;
using Werkwoorden.Content;
using Werkwoorden.Domain.Exercises;
using Werkwoorden.Web.Services;

namespace Werkwoorden.Web.Components;

/// <summary>
/// Base for Kaarten, Kiezen and Invullen: finds the verb set the page works with.
/// A set in the URL is used at once (also during prerender); an empty URL falls back to the last
/// set remembered in the browser after the first render, and then to the default theme.
/// Every set gets a seed, so the same link gives the same verbs and questions.
/// </summary>
public abstract class ExercisePage : ComponentBase
{
    [Inject]
    protected ContentStore Content { get; set; } = default!;

    [Inject]
    protected BrowserStorage Storage { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected AddressBar Address { get; set; } = default!;

    protected VerbSetRequest Request { get; private set; } = VerbSetRequest.ForTheme(VerbSetDescriber.DefaultTheme);

    protected VerbSet Set { get; private set; } = new([], 0, false);

    protected bool IsSetLoaded { get; private set; }

    /// <summary>Input for the mode's generator; the random source follows the set's seed.</summary>
    protected ExerciseContext Context =>
        new(Request, Set.Verbs, Content.Sentences, Content.Texts, new Random(Request.Seed ?? 0));

    /// <summary>The page builds its exercise from <see cref="Request"/> and <see cref="Set"/>.</summary>
    protected abstract void OnSetLoaded();

    /// <summary>Work that needs the browser (localStorage, JS); runs once after the set is known.</summary>
    protected virtual Task OnFirstRenderAsync() => Task.CompletedTask;

    protected override void OnInitialized()
    {
        var fromUrl = VerbSetRequest.Parse(QueryReader.From(Navigation.Uri));
        if (fromUrl.IsEmpty)
        {
            return;
        }

        LoadSet(fromUrl);
        if (fromUrl.Seed is null)
        {
            // Put the chosen seed in the address (review B-07). During prerender this answers with a
            // redirect, so the prerendered and the interactive page show the same questions,
            // and the address can be shared.
            Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("seed", Request.Seed), replace: true);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        if (!IsSetLoaded)
        {
            LoadSet(VerbSetDescriber.Resolve(Navigation.Uri, await Storage.GetAsync(BrowserStorage.LastSetKey)));
        }

        await OnFirstRenderAsync();
        StateHasChanged();
    }

    /// <summary>The same set with a new random choice (a new series or round).</summary>
    /// <remarks>
    /// The new seed also goes into the address, so a reload or a shared link shows this round, not the
    /// previous one (second review, N-07).
    /// </remarks>
    protected async Task NewRound()
    {
        LoadSet(Request with { Seed = Random.Shared.Next(1, 1_000_000) });
        var path = new Uri(Navigation.Uri).AbsolutePath;
        await Address.ReplaceAsync($"{path}?{Request.ToQueryString()}");
    }

    protected void LoadSet(VerbSetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request.Seed is null ? request.WithSeed(Random.Shared.Next(1, 1_000_000)) : request;
        Set = VerbSetPicker.Pick(Content.Verbs, Request);
        IsSetLoaded = true;
        OnSetLoaded();
    }
}
