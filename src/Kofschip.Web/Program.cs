using System.Globalization;
using Kofschip.Content;
using Kofschip.Domain.Progress;
using Kofschip.Web.Components;
using Kofschip.Web.Progress;
using Kofschip.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .RegisterPersistentService<LanguageSettings>(RenderMode.InteractiveServer);

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = LanguageSettings.InterfaceLanguages.Select(c => new CultureInfo(c)).ToList();
    options.DefaultRequestCulture = new RequestCulture(LanguageSettings.DefaultInterfaceLanguage);
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.FallBackToParentUICultures = true;
    options.FallBackToParentCultures = true;

    // Cookie (the visitor's choice) first, then the browser language on the first visit.
    options.RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider(),
    ];
});

// Content is loaded once at startup and shared by all requests.
builder.Services.AddSingleton(_ => ContentStore.Load());
builder.Services.AddScoped<LanguageSettings>();
builder.Services.AddScoped<BrowserStorage>();
builder.Services.Configure<SiteInfo>(builder.Configuration.GetSection("Site"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IProgressStore, BrowserProgressStore>();
builder.Services.AddScoped<ProgressService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRequestLocalization();
app.UseLanguageSettings();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapLanguageEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
