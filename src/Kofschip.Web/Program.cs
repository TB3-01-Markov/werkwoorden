using Kofschip.Content;
using Kofschip.Domain.Progress;
using Kofschip.Web.Components;
using Kofschip.Web.Progress;
using Kofschip.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Content is loaded once at startup and shared by all requests.
builder.Services.AddSingleton(_ => ContentStore.Load());
builder.Services.AddScoped<LanguageSettings>();
builder.Services.AddScoped<BrowserStorage>();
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

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
