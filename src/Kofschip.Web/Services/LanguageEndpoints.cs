using Microsoft.AspNetCore.Localization;

namespace Kofschip.Web.Services;

/// <summary>Language cookies: reading them per request and the /taal endpoint that sets them.</summary>
public static class LanguageEndpoints
{
    public static IApplicationBuilder UseLanguageSettings(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var settings = context.RequestServices.GetRequiredService<LanguageSettings>();
            var culture = context.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture.TwoLetterISOLanguageName;
            settings.InterfaceLanguage = culture is not null && LanguageSettings.InterfaceLanguages.Contains(culture)
                ? culture
                : LanguageSettings.DefaultInterfaceLanguage;
            await next(context);
        });

    /// <summary>GET /taal?lang=ru&amp;terug=/kiezen — stores the interface language for a year and goes back.</summary>
    public static IEndpointRouteBuilder MapLanguageEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/taal", (HttpContext context, string? lang, string? terug) =>
        {
            if (lang is not null && LanguageSettings.InterfaceLanguages.Contains(lang))
            {
                context.Response.Cookies.Append(
                    CookieRequestCultureProvider.DefaultCookieName,
                    CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(lang)),
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true });
            }

            return Results.LocalRedirect(SafeReturnUrl(terug));
        });
        return endpoints;
    }

    /// <summary>Only local paths are allowed as a return address (no open redirects).</summary>
    public static string SafeReturnUrl(string? url) =>
        !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal)
            ? url
            : "/";
}
