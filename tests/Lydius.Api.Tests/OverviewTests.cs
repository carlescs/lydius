using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>The home page's overview and the project page's trend. Its own server, so the overview sees only these projects.</summary>
public sealed class OverviewTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_sums_the_latest_main_analyses_and_tracks_them_day_by_day()
    {
        var (alphaId, alpha) = await server.CreateProjectAsync("alpha");
        var (betaId, beta) = await server.CreateProjectAsync("beta");
        var (idleId, _) = await server.CreateProjectAsync("idle");

        // alpha: one finding ten days ago, three now. beta: two today, plus a failing feature branch.
        var old = await UploadAsync(alpha, "main", "a1a1a1a", Finding("A", Severity.Low));
        await BackdateAsync(old.AnalysisId, days: 10);
        await UploadAsync(alpha, "main", "a2a2a2a", Finding("A", Severity.Low), Finding("B", Severity.Medium), Finding("S", Severity.High, FindingKind.Secret));
        await UploadAsync(beta, "main", "b1b1b1b", Finding("C", Severity.Critical), Finding("D", Severity.Low));
        var feature = await UploadAsync(beta, "feature/x", "b2b2b2b", Finding("C", Severity.Critical), Finding("D", Severity.Low), Finding("E", Severity.High));

        using var client = await ReaderAsync();
        var overview = (await client.GetFromJsonAsync<Overview>("/api/overview?days=14", Ct))!;

        Assert.Equal(14, overview.Days);
        Assert.Equal(["alpha", "beta", "idle"], overview.Projects.Select(p => p.Name));
        Assert.Equal([alphaId, betaId, idleId], overview.Projects.Select(p => p.Id));
        Assert.Equal("a2a2a2a", overview.Projects[0].LatestMainAnalysis!.CommitSha);
        Assert.Equal(GateStatus.Passed, overview.Projects[1].LatestMainAnalysis!.Gate); // a first analysis sets the baseline
        Assert.Null(overview.Projects[2].LatestMainAnalysis);
        Assert.Empty(overview.Projects[2].Severities);
        Assert.Equal(
            [(Severity.High, 1), (Severity.Medium, 1), (Severity.Low, 1)],
            overview.Projects[0].Severities.Select(s => (s.Severity, s.Count)));

        Assert.Equal(
            [(Severity.Critical, 1), (Severity.High, 1), (Severity.Medium, 1), (Severity.Low, 2)],
            overview.Severities.Select(s => (s.Severity, s.Count)));
        Assert.Equal([(FindingKind.Sca, 4), (FindingKind.Secret, 1)], overview.Kinds.Select(k => (k.Kind, k.Count)));

        Assert.Equal(14, overview.Trend.Count);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), overview.Trend[^1].Date);
        Assert.Equal([0, 0, 0], overview.Trend.Take(3).Select(d => d.OpenIssues)); // before alpha's first analysis
        Assert.Equal(1, overview.Trend[^11].OpenIssues);
        Assert.Equal(1, overview.Trend[^2].OpenIssues);
        Assert.Equal(5, overview.Trend[^1].OpenIssues);
        Assert.Equal((1, 0), (overview.Trend[^11].PassedAnalyses, overview.Trend[^11].FailedAnalyses));
        // Today: alpha brought in a new high (failed), beta set its baseline (passed), feature/x a new high (failed).
        Assert.Equal((1, 2), (overview.Trend[^1].PassedAnalyses, overview.Trend[^1].FailedAnalyses));

        Assert.Equal(feature.AnalysisId, overview.RecentAnalyses[0].Analysis.Id);
        Assert.Equal(GateStatus.Failed, overview.RecentAnalyses[0].Analysis.Gate);
        Assert.Equal(("beta", "feature/x"), (overview.RecentAnalyses[0].ProjectName, overview.RecentAnalyses[0].Analysis.BranchName));
        Assert.Equal(old.AnalysisId, overview.RecentAnalyses[^1].Analysis.Id);
    }

    private async Task BackdateAsync(Guid analysisId, int days)
    {
        await using var db = server.Database.CreateDbContext();
        var analysis = await db.Analyses.SingleAsync(a => a.Id == analysisId, Ct);
        analysis.CreatedAt = analysis.CreatedAt.AddDays(-days);
        await db.SaveChangesAsync(Ct);
    }

    private async Task<HttpClient> ReaderAsync() => (await server.CreateSignedInUserAsync(isAdmin: false)).Client;

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, Severity severity, FindingKind kind = FindingKind.Sca) => new(
        ruleId,
        kind,
        severity,
        $"Problem {ruleId}",
        "package-lock.json",
        Line: null,
        Fingerprint.Compute(ruleId, "package-lock.json", "npm:pkg", null).Value,
        HelpUri: null);
}

/// <summary>The trend of a branch and the overview's limits; a server of its own, so <see cref="OverviewTests"/> keeps exact totals.</summary>
public sealed class TrendTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_starts_from_analyses_before_the_window()
    {
        var (_, token) = await server.CreateProjectAsync($"early-{Guid.NewGuid():N}");
        var early = await UploadAsync(token, "main", "e1e1e1e", Finding("X", Severity.Info), Finding("Y", Severity.Info));
        await BackdateAsync(early.AnalysisId, days: 200);

        using var client = await ReaderAsync();
        var overview = (await client.GetFromJsonAsync<Overview>("/api/overview?days=1000", Ct))!;

        Assert.Equal(OverviewEndpoints.MaxDays, overview.Days);
        Assert.Equal(OverviewEndpoints.MaxDays, overview.Trend.Count);
        Assert.All(overview.Trend, d => Assert.True(d.OpenIssues >= 2));
    }

    [Fact]
    public async Task Trend_lists_a_branch_oldest_first_with_severities()
    {
        var (id, token) = await server.CreateProjectAsync($"trend-{Guid.NewGuid():N}");
        await UploadAsync(token, "main", "c1c1c1c", Finding("A", Severity.High));
        await UploadAsync(token, "main", "c2c2c2c", Finding("A", Severity.High), Finding("B", Severity.High), Finding("C", Severity.Info));
        await UploadAsync(token, "main", "c3c3c3c");

        using var client = await ReaderAsync();
        var branchId = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.Branches.Single().Id;
        var trend = (await client.GetFromJsonAsync<List<TrendPoint>>($"/api/branches/{branchId}/trend?limit=2", Ct))!;

        Assert.Equal(["c2c2c2c", "c3c3c3c"], trend.Select(p => p.Analysis.CommitSha));
        Assert.Equal([(Severity.High, 2), (Severity.Info, 1)], trend[0].Severities.Select(s => (s.Severity, s.Count)));
        Assert.Empty(trend[1].Severities);
        Assert.Equal(3, trend[1].Analysis.FixedIssues);
    }

    [Fact]
    public async Task Overview_and_trend_need_a_reader()
    {
        var (id, token) = await server.CreateProjectAsync($"auth-{Guid.NewGuid():N}");
        await UploadAsync(token, "main", "d1d1d1d");
        using var reader = await ReaderAsync();
        var branchId = (await reader.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.Branches.Single().Id;
        using var anonymous = server.CreateClient(bearerToken: null);
        using var project = server.CreateClient(token);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        foreach (var path in new[] { "/api/overview", $"/api/branches/{branchId}/trend" })
        {
            var uri = new Uri(path, UriKind.Relative);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(uri, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await project.GetAsync(uri, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(uri, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await reader.GetAsync(uri, Ct)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await reader.GetAsync(new Uri($"/api/branches/{Guid.NewGuid()}/trend", UriKind.Relative), Ct)).StatusCode);
    }

    private async Task BackdateAsync(Guid analysisId, int days)
    {
        await using var db = server.Database.CreateDbContext();
        var analysis = await db.Analyses.SingleAsync(a => a.Id == analysisId, Ct);
        analysis.CreatedAt = analysis.CreatedAt.AddDays(-days);
        await db.SaveChangesAsync(Ct);
    }

    private async Task<HttpClient> ReaderAsync() => (await server.CreateSignedInUserAsync(isAdmin: false)).Client;

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, Severity severity, FindingKind kind = FindingKind.Sca) => new(
        ruleId,
        kind,
        severity,
        $"Problem {ruleId}",
        "package-lock.json",
        Line: null,
        Fingerprint.Compute(ruleId, "package-lock.json", "npm:pkg", null).Value,
        HelpUri: null);
}
