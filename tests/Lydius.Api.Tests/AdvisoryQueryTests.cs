using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lydius.Api.Tests;

public sealed class AdvisoryQueryTests : IClassFixture<AdvisoryQueryTests.Fixture>
{
    private readonly Fixture fixture;

    public AdvisoryQueryTests(Fixture fixture) => this.fixture = fixture;

    [Fact]
    public async Task Returns_advisories_affecting_the_queried_versions()
    {
        var response = await QueryAsync(
            new PackageVersion(Ecosystem.Npm, "lodash", "4.17.20"),
            new PackageVersion(Ecosystem.Npm, "lodash", "4.17.21"),
            new PackageVersion(Ecosystem.NuGet, "System.Text.Encodings.Web", "4.5.0"),
            new PackageVersion(Ecosystem.NuGet, "Unrelated.Package", "1.0.0"));

        Assert.Equal(
            [
                new AdvisoryMatch(
                    new PackageVersion(Ecosystem.Npm, "lodash", "4.17.20"),
                    "GHSA-35jh-r3h4-6jhm",
                    "Command Injection in lodash",
                    Severity.High,
                    ["CVE-2021-23337"],
                    ["4.17.21"]),
                new AdvisoryMatch(
                    new PackageVersion(Ecosystem.NuGet, "System.Text.Encodings.Web", "4.5.0"),
                    "GHSA-ghhp-997w-qr28",
                    ".NET Core Remote Code Execution Vulnerability",
                    Severity.Critical,
                    ["BIT-dotnet-2021-26701", "BIT-dotnet-sdk-2021-26701", "CVE-2021-26701"],
                    ["4.5.1"]),
            ],
            response.Matches.OrderBy(m => m.AdvisoryId),
            new MatchComparer());
    }

    [Fact]
    public async Task Package_names_match_case_insensitively()
    {
        var response = await QueryAsync(new PackageVersion(Ecosystem.NuGet, "NEWTONSOFT.JSON", "12.0.3"));

        var match = Assert.Single(response.Matches);
        Assert.Equal("NEWTONSOFT.JSON", match.Package.Name);
        Assert.Equal("GHSA-5crp-9r3c-p9vr", match.AdvisoryId);
    }

    [Fact]
    public async Task Withdrawn_advisories_never_match()
    {
        var response = await QueryAsync(new PackageVersion(Ecosystem.Npm, "minimist", "1.2.5"));

        Assert.Empty(response.Matches);
    }

    [Fact]
    public async Task Uses_wire_format_with_osv_ecosystem_names_and_string_severities()
    {
        using var client = fixture.CreateClient();

        var response = await client.PostAsync(
            new Uri("/api/advisories/query", UriKind.Relative),
            new StringContent("""{"packages":[{"ecosystem":"npm","name":"lodash","version":"4.17.20"}]}""", System.Text.Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"ecosystem\":\"npm\"", json, StringComparison.Ordinal);
        Assert.Contains("\"severity\":\"High\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rejects_requests_over_the_size_limit()
    {
        using var client = fixture.CreateClient();
        var packages = Enumerable.Range(0, AdvisoryQueryRequest.MaxPackages + 1)
            .Select(i => new PackageVersion(Ecosystem.Npm, $"p{i}", "1.0.0"))
            .ToList();

        var response = await client.PostAsJsonAsync(
            "/api/advisories/query", new AdvisoryQueryRequest(packages), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<AdvisoryQueryResponse> QueryAsync(params PackageVersion[] packages)
    {
        using var client = fixture.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/advisories/query", new AdvisoryQueryRequest(packages), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AdvisoryQueryResponse>(TestContext.Current.CancellationToken))!;
    }

    private sealed class MatchComparer : IEqualityComparer<AdvisoryMatch>
    {
        public bool Equals(AdvisoryMatch? x, AdvisoryMatch? y) =>
            x is not null && y is not null
            && x.Package == y.Package && x.AdvisoryId == y.AdvisoryId && x.Summary == y.Summary && x.Severity == y.Severity
            && x.Aliases.SequenceEqual(y.Aliases) && x.FixedVersions.SequenceEqual(y.FixedVersions);

        public int GetHashCode(AdvisoryMatch obj) => obj.AdvisoryId.GetHashCode(StringComparison.Ordinal);
    }

    /// <summary>API on a fresh database seeded with the OSV fixtures (minimist's advisory marked withdrawn).</summary>
    public sealed class Fixture : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgresDatabase database = new();

        public async ValueTask InitializeAsync()
        {
            await database.InitializeAsync();
            await using var db = database.CreateDbContext();
            foreach (var file in Directory.EnumerateFiles(TestPaths.Fixture("osv"), "*.json"))
            {
                var osv = OsvJson.Deserialize(await File.ReadAllTextAsync(file));
                db.Advisories.Add(new Advisory
                {
                    Id = osv.Id,
                    Summary = osv.Summary,
                    Severity = AdvisorySeverity.FromOsv(osv),
                    Aliases = [.. osv.Aliases],
                    Modified = osv.Modified,
                    Withdrawn = osv.Id == "GHSA-xvch-5gv4-984h" ? DateTimeOffset.UtcNow : null,
                    Packages = [.. osv.Affected
                        .Where(a => EcosystemExtensions.TryParseOsvName(a.Package.Ecosystem, out _))
                        .Select(a => new AdvisoryPackage
                        {
                            AdvisoryId = osv.Id,
                            Ecosystem = a.Package.Ecosystem == "npm" ? Ecosystem.Npm : Ecosystem.NuGet,
                            Name = a.Package.Name.ToLowerInvariant(),
                            AffectedJson = JsonSerializer.Serialize(a, OsvJson.Options),
                        })],
                });
            }

            await db.SaveChangesAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Lydius", database.ConnectionString);
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await database.DisposeAsync();
        }
    }
}
