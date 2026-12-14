using System.Globalization;
using Werkwoorden.Content;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Reports;
using Werkwoorden.Infrastructure;
using Werkwoorden.Infrastructure.Reports;
using Microsoft.EntityFrameworkCore;
using Werkwoorden.Web.Components;
using Werkwoorden.Web.Progress;
using Werkwoorden.Web.Services;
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
builder.Services.AddSingleton(sp =>
{
    var content = ContentStore.Load();
    var icons = Path.Combine(sp.GetRequiredService<IWebHostEnvironment>().WebRootPath ?? string.Empty, "icons");
    ContentValidator.EnsureValid(content, Directory.Exists(icons) ? icons : null);
    return content;
});
builder.Services.AddScoped<LanguageSettings>();
builder.Services.AddScoped<BrowserStorage>();
builder.Services.Configure<ExerciseOptions>(builder.Configuration.GetSection("Exercises"));
builder.Services.Configure<SiteInfo>(builder.Configuration.GetSection("Site"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IProgressStore, BrowserProgressStore>();
builder.Services.AddScoped<ProgressService>();

// User data in SQLite. The file must be on a persistent volume in production (see README).
builder.Services.AddDbContextFactory<WerkwoordenDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Werkwoorden") ?? "Data Source=werkwoorden.db"));
builder.Services.AddSingleton<IContentReportStore, EfContentReportStore>();

var app = builder.Build();

// Migrations are applied at startup.
using (var scope = app.Services.CreateScope())
{
    await using var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<WerkwoordenDbContext>>().CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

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

await app.RunAsync();

public partial class Program;
