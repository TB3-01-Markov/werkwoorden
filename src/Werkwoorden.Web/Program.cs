using Microsoft.AspNetCore.Components.Web;
using Werkwoorden.Web;
using Werkwoorden.Web.Components;
using Werkwoorden.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .RegisterPersistentService<LanguageSettings>(RenderMode.InteractiveServer);

builder.Services
    .AddWerkwoordenLocalization()
    .AddWerkwoordenContent()
    .AddWerkwoordenExercises(builder.Configuration)
    .AddWerkwoordenData(builder.Configuration);

var app = builder.Build();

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
app.MapLanguageEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();

public partial class Program;
