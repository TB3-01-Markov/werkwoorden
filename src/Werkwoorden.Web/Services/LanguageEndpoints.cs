using Microsoft.AspNetCore.Localization;

namespace Werkwoorden.Web.Services;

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

            var chosen = context.Request.Cookies[LanguageSettings.TranslationCookie];
            settings.TranslationChosen = chosen is not null && Content.ContentStore.TranslationLanguages.Contains(chosen);
            settings.TranslationLanguage = settings.TranslationChosen
                ? chosen!
                : LanguageSettings.DefaultTranslationFor(settings.InterfaceLanguage);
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
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true, Secure = context.Request.IsHttps });
            }

            return Results.LocalRedirect(SafeReturnUrl(terug));
        });

        // GET /vertaling?lang=ru&terug=… — translation language; "auto" follows the interface language again.
        endpoints.MapGet("/vertaling", (HttpContext context, string? lang, string? terug) =>
        {
            if (lang == "auto")
            {
                context.Response.Cookies.Delete(LanguageSettings.TranslationCookie);
            }
            else if (lang is not null && Content.ContentStore.TranslationLanguages.Contains(lang))
            {
                context.Response.Cookies.Append(
                    LanguageSettings.TranslationCookie,
                    lang,
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true, Secure = context.Request.IsHttps });
            }

            return Results.LocalRedirect(SafeReturnUrl(terug));
        });
        return endpoints;
    }

    /// <summary>
    /// Only local paths are allowed as a return address (no open redirects). Control characters are refused
    /// too: browsers drop tabs and line breaks, so "/\t/evil.example" would become "//evil.example",
    /// and <c>Results.LocalRedirect</c> throws on them (a 500 instead of a redirect).
    /// </summary>
    public static string SafeReturnUrl(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
        && url.All(c => c is >= ' ' and <= '~')   // printable ASCII only: a Location header allows nothing else (N-04)
            ? url
            : "/";
}
