using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Werkwoorden.Tests.Integration;

/// <summary>
/// The whole site in memory (WebApplicationFactory): middleware, endpoints and headers, i.e. what a hosting
/// and a browser see. Runs as Production, with its own temporary database and key folder.
/// </summary>
public sealed class SiteFactory : WebApplicationFactory<Program>
{
    private readonly string _folder = Directory.CreateTempSubdirectory("werkwoorden-site-").FullName;

    public string KeysFolder => Path.Combine(_folder, "keys");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Werkwoorden", $"Data Source={Path.Combine(_folder, "werkwoorden.db")}");
        builder.UseSetting("DataProtection:KeysPath", KeysFolder);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // A file may still be open on some systems; the temp folder is cleaned up later anyway.
        }
    }
}

public sealed class SiteTests(SiteFactory factory) : IClassFixture<SiteFactory>
{
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Fact]
    public async Task Start_page_has_the_security_headers_and_no_server_name()
    {
        var response = await _client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
        Assert.Contains("object-src 'none'", Header(response, "Content-Security-Policy"), StringComparison.Ordinal);
        Assert.False(response.Headers.Contains("Server"));
    }

    [Theory]
    [InlineData("/nope")]
    [InlineData("/werkwoorden/bestaatniet")]
    [InlineData("/uitleg/bestaatniet")]
    public async Task Unknown_pages_answer_404(string path)
    {
        var response = await _client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_exercise_link_without_seed_redirects_to_one_with_a_seed()
    {
        var response = await _client.GetAsync(new Uri("/kiezen?thema=beweging", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Matches(@"^/kiezen\?thema=beweging&seed=\d+$", response.Headers.Location!.PathAndQuery);
    }

    [Theory]
    [InlineData("/werkwoorden?q=liep", "/werkwoorden?q=liep")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/%09/evil.example", "/")]
    [InlineData("/werkwoorden?q=ge%C3%ABindigd", "/")]
    public async Task Language_links_only_go_back_to_this_site(string back, string expected)
    {
        var response = await _client.GetAsync(new Uri($"/taal?lang=nl&terug={Uri.EscapeDataString(Uri.UnescapeDataString(back))}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location!.OriginalString);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.Contains("HttpOnly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_verb_page_has_one_address()
    {
        var response = await _client.GetAsync(new Uri("/werkwoorden/LOPEN", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/werkwoorden/lopen", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task Health_check_reports_healthy()
    {
        var response = await _client.GetAsync(new Uri("/healthz", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_error_page_is_the_sites_own()
    {
        var html = await _client.GetStringAsync(new Uri("/Error", UriKind.Relative));

        Assert.Contains("Something went wrong", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Data_protection_keys_are_kept_in_the_configured_folder()
    {
        // Rendering a page with a form creates an antiforgery token, which needs a key.
        await _client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.NotEmpty(Directory.GetFiles(factory.KeysFolder, "key-*.xml"));
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values)
        : response.Content.Headers.TryGetValues(name, out var content) ? string.Join(",", content)
        : string.Empty;
}
