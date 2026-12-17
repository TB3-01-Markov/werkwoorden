using Microsoft.AspNetCore.Components.Web;
using Werkwoorden.Web;
using Werkwoorden.Web.Components;
using Werkwoorden.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// The server does not need to tell which web server it is.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Hosting platforms (velixir, Railway, Heroku …) give the port in PORT and expect the app on every interface.
// It wins over ASPNETCORE_URLS, which a build pack may set to a port nobody routes to.
if (int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var port) && port is > 0 and < 65536)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}
builder.Services.AddWerkwoordenHosting(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()

    // Safety margin for browser → server messages; large values (progress) are read as streams anyway.
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 256 * 1024)
    .RegisterPersistentService<LanguageSettings>(RenderMode.InteractiveServer);

builder.Services
    .AddWerkwoordenLocalization()
    .AddWerkwoordenContent()
    .AddWerkwoordenExercises(builder.Configuration)
    .AddWerkwoordenData(builder.Configuration, builder.Environment.ContentRootPath);

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

// First: behind the hosting's proxy, the scheme (https) and the visitor's address come from its headers.
app.UseForwardedHeaders();
app.UseSecurityHeaders();

// Load and validate the content now: broken content must stop the start, not the first request.
app.Services.GetRequiredService<Werkwoorden.Content.ContentStore>();
await app.MigrateDatabaseAsync();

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
app.MapHealthChecks("/healthz");
app.MapHealthChecks("/health");   // the default path of the hosting's health probe
app.MapLanguageEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();

public partial class Program;
