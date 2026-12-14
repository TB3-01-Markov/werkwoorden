using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Werkwoorden.Content;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Reports;
using Werkwoorden.Infrastructure;
using Werkwoorden.Infrastructure.Reports;
using Werkwoorden.Web.Progress;
using Werkwoorden.Web.Services;

namespace Werkwoorden.Web;

/// <summary>Service registration per area, so Program.cs stays a short list.</summary>
public static class ServiceRegistration
{
    /// <summary>Interface languages: .resx strings, cookie first, then the browser language.</summary>
    public static IServiceCollection AddWerkwoordenLocalization(this IServiceCollection services)
    {
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var cultures = LanguageSettings.InterfaceLanguages.Select(c => new CultureInfo(c)).ToList();
            options.DefaultRequestCulture = new RequestCulture(LanguageSettings.DefaultInterfaceLanguage);
            options.SupportedCultures = cultures;
            options.SupportedUICultures = cultures;
            options.FallBackToParentUICultures = true;
            options.FallBackToParentCultures = true;
            options.RequestCultureProviders =
            [
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider(),
            ];
        });
        services.AddScoped<LanguageSettings>();
        return services;
    }

    /// <summary>Content is loaded and validated once at startup and shared by all requests.</summary>
    public static IServiceCollection AddWerkwoordenContent(this IServiceCollection services)
    {
        services.AddSingleton(sp =>
        {
            var content = ContentStore.Load();
            var icons = Path.Combine(sp.GetRequiredService<IWebHostEnvironment>().WebRootPath ?? string.Empty, "icons");
            ContentValidator.EnsureValid(content, Directory.Exists(icons) ? icons : null);
            return content;
        });
        return services;
    }

    /// <summary>Guest progress in the browser, settings and timing of the exercises.</summary>
    public static IServiceCollection AddWerkwoordenExercises(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<BrowserStorage>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IProgressStore, BrowserProgressStore>();
        services.AddScoped<ProgressService>();
        services.Configure<ExerciseOptions>(configuration.GetSection("Exercises"));
        services.Configure<SiteInfo>(configuration.GetSection("Site"));
        return services;
    }

    /// <summary>User data in SQLite. In production the file must be on a persistent volume.</summary>
    public static IServiceCollection AddWerkwoordenData(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContextFactory<WerkwoordenDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Werkwoorden") ?? "Data Source=werkwoorden.db"));
        services.AddSingleton<IContentReportStore, EfContentReportStore>();
        return services;
    }

    /// <summary>Applies EF Core migrations at startup.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await using var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<WerkwoordenDbContext>>().CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }
}
