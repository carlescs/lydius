using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Api.Dependencies;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Lydius.Api.Tests;

public sealed class PackageMetadataTests : IAsyncLifetime
{
    private readonly PostgresDatabase database = new();

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Registry_client_parses_npm_and_nuget_descriptions_and_escapes_scoped_names()
    {
        var handler = new FakeRegistryHandler()
            .MapText("/@angular/core/22.3.0", """{"name":"@angular/core","version":"22.3.0","description":"Angular   core\nframework"}""")
            .MapText(
                "/v3-flatcontainer/newtonsoft.json/13.0.3/newtonsoft.json.nuspec",
                """
                <?xml version="1.0" encoding="utf-8"?>
                <package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
                  <metadata>
                    <id>Newtonsoft.Json</id>
                    <version>13.0.3</version>
                    <description>
                      Json.NET is a popular high-performance
                      JSON framework for .NET
                    </description>
                  </metadata>
                </package>
                """)
            .MapText(
                "/v3-flatcontainer/placeholder.pkg/1.0.0/placeholder.pkg.nuspec",
                "<package><metadata><description>Package Description</description></metadata></package>")
            .Map("/flaky-pkg/1.0.0", () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        using var http = new HttpClient(handler);
        var client = new PackageRegistryClient(
            new SingleHttpClientFactory(http),
            Options.Create(new PackageMetadataOptions()),
            NullLogger<PackageRegistryClient>.Instance);

        var scopedUrl = client.BuildUrl(Ecosystem.Npm, "@angular/core", "22.3.0");
        Assert.Contains("@angular%2Fcore/22.3.0", scopedUrl.AbsoluteUri, StringComparison.Ordinal);

        var nugetUrl = client.BuildUrl(Ecosystem.NuGet, "Newtonsoft.Json", "13.0.3.0");
        Assert.EndsWith("/newtonsoft.json/13.0.3/newtonsoft.json.nuspec", nugetUrl.AbsoluteUri, StringComparison.Ordinal);

        var ct = TestContext.Current.CancellationToken;
        var npm = await client.FetchDescriptionAsync(Ecosystem.Npm, "@angular/core", "22.3.0", ct);
        Assert.Equal(PackageLookupResult.Resolved("Angular core framework"), npm);

        var nuget = await client.FetchDescriptionAsync(Ecosystem.NuGet, "Newtonsoft.Json", "13.0.3.0", ct);
        Assert.Equal(PackageLookupResult.Resolved("Json.NET is a popular high-performance JSON framework for .NET"), nuget);

        var placeholder = await client.FetchDescriptionAsync(Ecosystem.NuGet, "Placeholder.Pkg", "1.0.0", ct);
        Assert.Equal(PackageLookupResult.Resolved(null), placeholder);

        var missing = await client.FetchDescriptionAsync(Ecosystem.Npm, "private-internal-pkg", "1.0.0", ct);
        Assert.Equal(PackageLookupResult.Resolved(null), missing);

        var transient = await client.FetchDescriptionAsync(Ecosystem.Npm, "flaky-pkg", "1.0.0", ct);
        Assert.True(transient.Retryable);
        Assert.Null(transient.Description);
    }

    [Fact]
    public async Task Upload_enriches_dependencies_via_worker_and_caches_descriptions_in_postgres()
    {
        var ct = TestContext.Current.CancellationToken;
        var handler = new FakeRegistryHandler()
            .MapText("/lodash/4.17.21", """{"description":"Lodash modular utilities."}""")
            .MapText(
                "/v3-flatcontainer/newtonsoft.json/13.0.3/newtonsoft.json.nuspec",
                "<package><metadata><description>Popular JSON framework for .NET.</description></metadata></package>");

        await using var factory = new RegistryFactory(database.ConnectionString, handler);
        var (_, token) = await CreateProjectAsync(factory, ct);

        using var uploadClient = factory.CreateClient();
        uploadClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        UploadedDependency[] deps =
        [
            new(Ecosystem.Npm, "lodash", "4.17.21", true, "web/package-lock.json"),
            new(Ecosystem.Npm, "internal-only-pkg", "1.0.0", true, "web/package-lock.json"),
            new(Ecosystem.NuGet, "Newtonsoft.Json", "13.0.3", true, "api/packages.lock.json"),
        ];
        var upload = await uploadClient.PostAsJsonAsync(
            "/api/analyses",
            new AnalysisUploadRequest("main", "a1a1a1a", [], deps),
            ct);
        upload.EnsureSuccessStatusCode();
        var analysisId = (await upload.Content.ReadFromJsonAsync<AnalysisUploadResponse>(ct))!.AnalysisId;

        using var reader = factory.CreateClient();
        reader.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", LydiusTestServer.AdminKey);

        // Poll briefly for the background PackageMetadataWorker to finish caching the uploaded batch.
        DependencyList? list = null;
        for (var i = 0; i < 40; i++)
        {
            list = await reader.GetFromJsonAsync<DependencyList>($"/api/analyses/{analysisId}/dependencies", ct);
            if (list is { PendingMetadata: false } && list.Items.Any(d => d.Description is not null))
            {
                break;
            }

            await Task.Delay(50, ct);
        }

        Assert.NotNull(list);
        Assert.False(list.PendingMetadata);
        var byName = list.Items.ToDictionary(d => d.Name);
        Assert.Equal("Lodash modular utilities.", byName["lodash"].Description);
        Assert.Equal("Popular JSON framework for .NET.", byName["Newtonsoft.Json"].Description);
        Assert.Null(byName["internal-only-pkg"].Description);

        // Cached 404 is not re-requested on subsequent loads.
        var requestsAfterFirstSync = handler.Requests.Count;
        var second = await reader.GetFromJsonAsync<DependencyList>($"/api/analyses/{analysisId}/dependencies", ct);
        await Task.Delay(50, ct);
        Assert.False(second!.PendingMetadata);
        Assert.Equal(requestsAfterFirstSync, handler.Requests.Count);

        await using var db = database.CreateDbContext();
        var cachedRows = await db.PackageMetadata.OrderBy(m => m.Name).ToListAsync(ct);
        Assert.Equal(3, cachedRows.Count);
        Assert.All(cachedRows, row => Assert.Null(row.RetryAt));
    }

    [Fact]
    public async Task Transient_errors_schedule_retry_and_recover_when_retry_window_expires()
    {
        var ct = TestContext.Current.CancellationToken;
        var fail = true;
        var handler = new FakeRegistryHandler().Map("/flaky/1.0.0", () =>
            fail
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"description":"Recovered package."}"""),
                });
        var fakeTime = new TestTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        await using var db = database.CreateDbContext();
        var service = new PackageMetadataService(
            db,
            new PackageRegistryClient(
                new SingleHttpClientFactory(new HttpClient(handler)),
                Options.Create(new PackageMetadataOptions()),
                NullLogger<PackageRegistryClient>.Instance),
            Options.Create(new PackageMetadataOptions { RetryDelay = TimeSpan.FromMinutes(30) }),
            fakeTime,
            NullLogger<PackageMetadataService>.Instance);

        var key = new PackageKey(Ecosystem.Npm, "flaky", "1.0.0");
        await service.FetchAndCacheBatchAsync([key], ct);

        // Immediately afterwards, it is still in backoff so it is not re-fetched.
        fail = false;
        var fetchedDuringBackoff = await service.FetchAndCacheBatchAsync([key], ct);
        Assert.Equal(0, fetchedDuringBackoff);

        // Once the retry window elapses, the next batch refreshes and caches the description.
        fakeTime.Advance(TimeSpan.FromMinutes(31));
        var fetchedAfterBackoff = await service.FetchAndCacheBatchAsync([key], ct);
        Assert.Equal(1, fetchedAfterBackoff);

        var row = await db.PackageMetadata.SingleAsync(ct);
        Assert.Equal("Recovered package.", row.Description);
        Assert.Null(row.RetryAt);
    }

    private static async Task<(Guid Id, string Token)> CreateProjectAsync(WebApplicationFactory<Program> factory, CancellationToken ct)
    {
        using var admin = factory.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", LydiusTestServer.AdminKey);
        var response = await admin.PostAsJsonAsync(
            "/api/admin/projects",
            new { name = $"meta-{Guid.NewGuid():N}", mainBranch = "main" },
            ct);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<CreatedProject>(ct);
        return (created!.Id, created.Token);
    }

    private sealed record CreatedProject(Guid Id, string Token);

    private sealed class TestTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan delta) => now += delta;
    }

    private sealed class SingleHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class FakeRegistryHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpResponseMessage>> routes = new(StringComparer.Ordinal);

        public List<string> Requests { get; } = [];

        public FakeRegistryHandler Map(string path, Func<HttpResponseMessage> response)
        {
            routes[path] = response;
            return this;
        }

        public FakeRegistryHandler MapText(string path, string body) =>
            Map(path, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);
            lock (Requests)
            {
                Requests.Add(path);
            }

            return Task.FromResult(routes.TryGetValue(path, out var response)
                ? response()
                : new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
        }
    }

    private sealed class RegistryFactory(string connectionString, HttpMessageHandler handler) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Lydius", connectionString);
            builder.UseSetting("Lydius:AdminApiKey", LydiusTestServer.AdminKey);
            builder.UseSetting("PackageMetadata:Enabled", "true");
            builder.ConfigureServices(services =>
            {
                services.AddHttpClient(PackageRegistryClient.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        }
    }
}
