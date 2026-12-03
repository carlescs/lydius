using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Lydius.Api.Tests;

public sealed class WebAppTests : IClassFixture<WebAppTests.WebAppFactory>
{
    private const string IndexHtml = "<!doctype html><title>Lydius test</title>";
    private readonly WebAppFactory factory;

    public WebAppTests(WebAppFactory factory) => this.factory = factory;

    [Theory]
    [InlineData("/")]
    [InlineData("/projects")]
    [InlineData("/projects/123/findings")]
    public async Task Client_side_routes_serve_index_html(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(IndexHtml, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/api/does-not-exist")]
    [InlineData("/health/nope")]
    [InlineData("/missing.js")]
    public async Task Unknown_api_routes_and_files_return_404(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>API host with a temporary wwwroot holding a stub index.html.</summary>
    public sealed class WebAppFactory : WebApplicationFactory<Program>
    {
        private readonly string webRoot = Directory.CreateTempSubdirectory("lydius-wwwroot-").FullName;

        public WebAppFactory() => File.WriteAllText(Path.Combine(webRoot, "index.html"), IndexHtml);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Lydius", "Host=localhost;Database=lydius_tests");
            builder.UseSetting("Lydius:MigrateOnStartup", "false");
            builder.ConfigureServices(InMemoryKeyRepository.Use);
            builder.UseWebRoot(webRoot);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(webRoot))
            {
                Directory.Delete(webRoot, recursive: true);
            }
        }
    }
}
