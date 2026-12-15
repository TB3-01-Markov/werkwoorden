using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace Werkwoorden.Web;

/// <summary>Settings for running behind a hosting's reverse proxy, and security headers.</summary>
public static class Hosting
{
    /// <summary>
    /// Forwarded headers (X-Forwarded-For/Proto) are trusted from the proxies in <c>Hosting:KnownProxies</c>;
    /// on a platform whose proxy address is not known in advance, <c>Hosting:TrustAllProxies=true</c> trusts
    /// any proxy (only safe when the app cannot be reached except through that proxy). Without either, only
    /// a proxy on the same machine (loopback) is trusted.
    /// </summary>
    public static IServiceCollection AddWerkwoordenHosting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            if (configuration.GetValue<bool>("Hosting:TrustAllProxies"))
            {
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            }

            foreach (var proxy in configuration.GetSection("Hosting:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });
        // Data Protection keys (antiforgery now, sign-in cookies with accounts in v2). In a container the default
        // folder is lost at every deploy, so on a hosting they go to the persistent volume: DataProtection:KeysPath.
        var dataProtection = services.AddDataProtection().SetApplicationName("Werkwoorden");
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            dataProtection.PersistKeysToFileSystem(Directory.CreateDirectory(keysPath));
        }

        return services;
    }

    /// <summary>
    /// Headers that cost nothing and close a few doors. The content security policy leaves scripts and styles
    /// to the defaults Blazor needs (an inline import map, style attributes) and restricts the rest.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
                headers["Content-Security-Policy"] =
                    "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; " +
                    "img-src 'self' data:; connect-src 'self'; object-src 'none'; base-uri 'self'; " +
                    "form-action 'self'; frame-ancestors 'self'";
                return Task.CompletedTask;
            });
            await next();
        });
}
