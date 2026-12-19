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
        services.AddScoped<AddressBar>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IProgressStore, BrowserProgressStore>();
        services.AddScoped<ProgressService>();
        services.Configure<ExerciseOptions>(configuration.GetSection("Exercises"));
        services.Configure<SiteInfo>(configuration.GetSection("Site"));
        return services;
    }

    /// <summary>User data in SQLite. In production the file must be on a persistent volume.</summary>
    public static IServiceCollection AddWerkwoordenData(this IServiceCollection services, IConfiguration configuration, string contentRoot)
    {
        var connectionString = SqliteConnection(configuration.GetConnectionString("Werkwoorden") ?? "Data Source=App_Data/werkwoorden.db", contentRoot);
        services.AddDbContextFactory<WerkwoordenDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<IContentReportStore, EfContentReportStore>();
        services.AddSingleton<DailyReportLimit>();
        services.AddScoped<ReportLimits>();
        return services;
    }

    /// <summary>
    /// A relative database path is taken from the app folder, not from the folder the process happened to
    /// start in, and its folder is created (default <c>App_Data/</c>: Windows hostings keep App_Data across
    /// deploys). An absolute path must exist: on a hosting it is a mounted volume (e.g.
    /// <c>ConnectionStrings__Werkwoorden="Data Source=/data/werkwoorden.db"</c>), and a missing volume must stop
    /// the start instead of silently writing into the container, where the data would be lost at the next deploy.
    /// </summary>
    public static string SqliteConnection(string connectionString, string contentRoot)
    {
        var builder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString);
        var path = builder.DataSource;
        if (string.IsNullOrEmpty(path) || path == ":memory:" || path.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var relative = !Path.IsPathRooted(path);
        builder.DataSource = Path.GetFullPath(path, contentRoot);
        var folder = Path.GetDirectoryName(builder.DataSource);
        if (relative && folder is not null)
        {
            // A folder inside the app (App_Data) is created on first start.
            Directory.CreateDirectory(folder);
        }
        else if (folder is not null && !Directory.Exists(folder))
        {
            throw new InvalidOperationException($"The database folder '{folder}' does not exist. Create it or mount the volume (ConnectionStrings:Werkwoorden).");
        }

        return builder.ToString();
    }

    /// <summary>Applies EF Core migrations at startup.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await using var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<WerkwoordenDbContext>>().CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }
}
