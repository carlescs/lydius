using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>Tests for the dashboard's advisory (CVE) pages: <c>GET /api/advisories</c> and <c>GET /api/advisories/{id}</c>.</summary>
public sealed class AdvisoryDashboardTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_requires_a_signed_in_user()
    {
        using var anonymous = server.CreateClient(bearerToken: null);

        var response = await anonymous.GetAsync("/api/advisories", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_returns_every_active_advisory_and_leaves_withdrawn_out()
    {
        using var client = await server.ReaderAsync();

        var page = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories", Ct);

        Assert.Equal(6, page!.Total);
        Assert.Equal(6, page.Items.Count);
        Assert.DoesNotContain(page.Items, a => a.Withdrawn is not null);
        Assert.DoesNotContain(page.Items, a => a.Id == "GHSA-xvch-5gv4-984h");
        Assert.Contains(page.Items, a => a.Id == "GHSA-35jh-r3h4-6jhm" && a.Severity == Severity.High);
        Assert.Contains(page.Items, a => a.Id == "GHSA-ghhp-997w-qr28" && a.Severity == Severity.Critical);
    }

    [Fact]
    public async Task List_searches_id_summary_and_aliases()
    {
        using var client = await server.ReaderAsync();

        var byId = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?q=lodash", Ct);
        Assert.Equal(["GHSA-35jh-r3h4-6jhm"], byId!.Items.Select(a => a.Id));

        var byAlias = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?q=CVE-2021-44228", Ct);
        Assert.Equal(["GHSA-jfh8-c2jp-5v3q"], byAlias!.Items.Select(a => a.Id));

        var bySummary = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?q=Spring", Ct);
        Assert.Equal(["GHSA-36p3-wjmg-h94x"], bySummary!.Items.Select(a => a.Id));
    }

    [Fact]
    public async Task List_filters_by_severity_and_ecosystem()
    {
        using var client = await server.ReaderAsync();

        // MAL-* advisories are Critical by definition (AdvisorySeverity.FromOsv).
        var critical = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?severity=Critical", Ct);
        Assert.Equal(4, critical!.Total);
        Assert.All(critical.Items, a => Assert.Equal(Severity.Critical, a.Severity));

        var npm = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?ecosystem=npm", Ct);
        Assert.Equal(["GHSA-35jh-r3h4-6jhm"], npm!.Items.Select(a => a.Id));

        var npmUpper = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?ecosystem=NPM", Ct);
        Assert.Equal(["GHSA-35jh-r3h4-6jhm"], npmUpper!.Items.Select(a => a.Id));

        var maven = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?ecosystem=Maven", Ct);
        Assert.Equal(2, maven!.Total);

        var invalid = await client.GetAsync("/api/advisories?ecosystem=RubyGems", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task List_sorts_by_published_and_pages()
    {
        // The fixture seed leaves Published null; set known dates to order by.
        await using (var db = server.Database.CreateDbContext())
        {
            foreach (var (id, published) in new[]
            {
                ("GHSA-35jh-r3h4-6jhm", new DateTimeOffset(2021, 5, 6, 0, 0, 0, TimeSpan.Zero)),
                ("GHSA-36p3-wjmg-h94x", new DateTimeOffset(2022, 3, 31, 0, 0, 0, TimeSpan.Zero)),
                ("GHSA-5crp-9r3c-p9vr", new DateTimeOffset(2022, 6, 22, 0, 0, 0, TimeSpan.Zero)),
                ("GHSA-ghhp-997w-qr28", new DateTimeOffset(2021, 4, 21, 0, 0, 0, TimeSpan.Zero)),
                ("GHSA-jfh8-c2jp-5v3q", new DateTimeOffset(2021, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                ("MAL-2026-20765", new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero)),
            })
            {
                var advisory = await db.Advisories.FindAsync([id], Ct);
                advisory!.Published = published;
            }
            await db.SaveChangesAsync(Ct);
        }

        using var client = await server.ReaderAsync();

        var first = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?sort=published&pageSize=2", Ct);

        Assert.Equal(6, first!.Total);
        Assert.Equal(2, first.Items.Count);
        Assert.Equal(1, first.Page);
        Assert.Equal(2, first.PageSize);
        // Most recently published first: MAL-2026-20765 (2026), then GHSA-5crp-9r3c-p9vr (2022-06).
        Assert.Equal(["MAL-2026-20765", "GHSA-5crp-9r3c-p9vr"], first.Items.Select(a => a.Id));

        var second = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?sort=published&pageSize=2&page=2", Ct);
        Assert.Equal(["GHSA-36p3-wjmg-h94x", "GHSA-jfh8-c2jp-5v3q"], second!.Items.Select(a => a.Id));

        var oldest = await client.GetFromJsonAsync<PagedResult<AdvisoryListItem>>("/api/advisories?sort=published&dir=asc&pageSize=2", Ct);
        Assert.Equal(["GHSA-ghhp-997w-qr28", "GHSA-35jh-r3h4-6jhm"], oldest!.Items.Select(a => a.Id));
    }

    [Fact]
    public async Task Detail_returns_the_affected_version_ranges()
    {
        using var client = await server.ReaderAsync();

        var detail = await client.GetFromJsonAsync<AdvisoryDetail>("/api/advisories/GHSA-35jh-r3h4-6jhm", Ct);

        Assert.Equal("Command Injection in lodash", detail!.Summary);
        Assert.Equal(Severity.High, detail.Severity);
        Assert.Equal(["CVE-2021-23337"], detail.Aliases);
        var lodash = Assert.Single(detail.Packages, p => p.Name == "lodash");
        Assert.Equal(Ecosystem.Npm, lodash.Ecosystem);
        var range = Assert.Single(lodash.Ranges);
        Assert.Equal("SEMVER", range.Type);
        Assert.Contains(range.Events, e => e.Introduced == "0");
        Assert.Contains(range.Events, e => e.Fixed == "4.17.21");
    }

    [Fact]
    public async Task Detail_of_an_unknown_id_is_not_found()
    {
        using var client = await server.ReaderAsync();

        var response = await client.GetAsync("/api/advisories/GHSA-0000-0000-0000", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Detail_of_a_withdrawn_advisory_is_still_shown()
    {
        using var client = await server.ReaderAsync();
        await using var db = server.Database.CreateDbContext();
        var withdrawn = await db.Advisories.FindAsync(["GHSA-xvch-5gv4-984h"], Ct);

        var detail = await client.GetFromJsonAsync<AdvisoryDetail>("/api/advisories/GHSA-xvch-5gv4-984h", Ct);

        Assert.NotNull(withdrawn);
        Assert.NotNull(detail);
        Assert.NotNull(detail.Withdrawn);
        Assert.Empty(detail.Packages);
    }
}
