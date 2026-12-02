using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Api.Tests;

public sealed class DashboardTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Projects_list_shows_the_latest_main_analysis()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        var (id, token) = await server.CreateProjectAsync(name);
        await UploadAsync(token, "main", "a1a1a1a", Finding("A", Severity.High));
        var latest = await UploadAsync(token, "main", "b2b2b2b", Finding("A", Severity.High), Finding("B", Severity.Critical));
        await UploadAsync(token, "feature/x", "c3c3c3c");

        using var client = server.CreateClient(bearerToken: null);
        var projects = await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct);

        var project = Assert.Single(projects!, p => p.Name == name);
        Assert.Equal((id, "main", 2), (project.Id, project.MainBranch, project.BranchCount));
        Assert.NotNull(project.LatestMainAnalysis);
        Assert.Equal(latest.AnalysisId, project.LatestMainAnalysis.Id);
        Assert.Equal((GateStatus.Failed, 1, 1, 0), (project.LatestMainAnalysis.Gate, project.LatestMainAnalysis.NewIssues, project.LatestMainAnalysis.ExistingIssues, project.LatestMainAnalysis.FixedIssues));
    }

    [Fact]
    public async Task Projects_without_analyses_have_no_latest_analysis()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        await server.CreateProjectAsync(name);

        using var client = server.CreateClient(bearerToken: null);
        var projects = await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct);

        var project = Assert.Single(projects!, p => p.Name == name);
        Assert.Equal(0, project.BranchCount);
        Assert.Null(project.LatestMainAnalysis);
    }

    [Fact]
    public async Task Project_detail_lists_main_first_then_most_recent_branches()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "feature/old", "a1a1a1a");
        await UploadAsync(token, "main", "b2b2b2b");
        await UploadAsync(token, "main", "c3c3c3c");
        var newest = await UploadAsync(token, "feature/new", "d4d4d4d");

        using var client = server.CreateClient(bearerToken: null);
        var detail = await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);

        Assert.Equal(["main", "feature/new", "feature/old"], detail!.Branches.Select(b => b.Name));
        Assert.Equal([true, false, false], detail.Branches.Select(b => b.IsMain));
        Assert.Equal([2, 1, 1], detail.Branches.Select(b => b.AnalysisCount));
        Assert.Equal(newest.AnalysisId, detail.Branches[1].LatestAnalysis!.Id);
        Assert.Equal("c3c3c3c", detail.Branches[0].LatestAnalysis!.CommitSha);
    }

    [Fact]
    public async Task Unknown_ids_are_not_found()
    {
        using var client = server.CreateClient(bearerToken: null);
        var missing = Guid.NewGuid();

        foreach (var path in new[]
        {
            $"/api/projects/{missing}", $"/api/branches/{missing}/analyses",
            $"/api/analyses/{missing}", $"/api/analyses/{missing}/findings",
        })
        {
            var response = await client.GetAsync(new Uri(path, UriKind.Relative), Ct);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, path);
        }
    }

    [Fact]
    public async Task Branch_history_is_newest_first_and_paged()
    {
        var (id, token) = await server.CreateProjectAsync();
        for (var i = 0; i < 5; i++)
        {
            await UploadAsync(token, "main", $"c{i}c{i}c{i}c");
        }

        using var client = server.CreateClient(bearerToken: null);
        var branchId = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.Branches.Single().Id;
        var page = await client.GetFromJsonAsync<PagedResult<AnalysisSummary>>($"/api/branches/{branchId}/analyses?page=2&pageSize=2", Ct);

        Assert.Equal((5, 2, 2), (page!.Total, page.Page, page.PageSize));
        Assert.Equal(["c2c2c2c", "c1c1c1c"], page.Items.Select(a => a.CommitSha));
    }

    [Fact]
    public async Task Analysis_detail_names_the_project_and_the_baseline()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        var (id, token) = await server.CreateProjectAsync(name);
        var main = await UploadAsync(token, "main", "a1a1a1a");
        var pr = await UploadAsync(token, "feature/x", "b2b2b2b");

        using var client = server.CreateClient(bearerToken: null);
        var detail = await client.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{pr.AnalysisId}", Ct);

        Assert.Equal((id, name), (detail!.ProjectId, detail.ProjectName));
        Assert.Equal(("feature/x", "b2b2b2b"), (detail.Analysis.BranchName, detail.Analysis.CommitSha));
        Assert.Equal(main.AnalysisId, detail.Analysis.BaselineAnalysisId);
        Assert.Equal(("main", "a1a1a1a"), (detail.BaselineBranch, detail.BaselineCommitSha));
    }

    [Fact]
    public async Task Findings_are_new_first_then_most_severe_with_facets()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var page = await GetFindingsAsync(analysisId, "");

        Assert.Equal(4, page.Total);
        Assert.Equal(["NEW-MED", "OLD-CRIT", "OLD-HIGH", "OLD-LOW"], page.Items.Select(f => f.RuleId));
        Assert.Equal([true, false, false, false], page.Items.Select(f => f.IsNew));
        Assert.Equal(
            [(Severity.Critical, 1), (Severity.High, 1), (Severity.Medium, 1), (Severity.Low, 1)],
            page.Facets.Severities.Select(s => (s.Severity, s.Count)));
        Assert.Equal(4, page.Facets.Rules.Count);
        Assert.Equal((1, 4), (page.Facets.NewCount, page.Facets.Total));
    }

    [Fact]
    public async Task Findings_filter_by_severity_rule_and_new_only_without_changing_facets()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var bySeverity = await GetFindingsAsync(analysisId, "?severity=Critical&severity=High");
        var byRule = await GetFindingsAsync(analysisId, "?ruleId=OLD-LOW");
        var newOnly = await GetFindingsAsync(analysisId, "?newOnly=true");
        var paged = await GetFindingsAsync(analysisId, "?pageSize=3&page=2");

        Assert.Equal(["OLD-CRIT", "OLD-HIGH"], bySeverity.Items.Select(f => f.RuleId));
        Assert.Equal(["OLD-LOW"], byRule.Items.Select(f => f.RuleId));
        Assert.Equal(["NEW-MED"], newOnly.Items.Select(f => f.RuleId));
        Assert.Equal(4, paged.Total);
        Assert.Equal(["OLD-LOW"], paged.Items.Select(f => f.RuleId));
        Assert.Equal(4, bySeverity.Facets.Total);
    }

    [Fact]
    public async Task Findings_reject_unknown_severities()
    {
        var analysisId = await AnalysisWithFindingsAsync();
        using var client = server.CreateClient(bearerToken: null);

        var response = await client.GetAsync(new Uri($"/api/analyses/{analysisId}/findings?severity=Bogus", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Guid> AnalysisWithFindingsAsync()
    {
        var (_, token) = await server.CreateProjectAsync();
        UploadedFinding[] old = [Finding("OLD-LOW", Severity.Low), Finding("OLD-CRIT", Severity.Critical), Finding("OLD-HIGH", Severity.High)];
        await UploadAsync(token, "main", "a1a1a1a", old);
        return (await UploadAsync(token, "main", "b2b2b2b", [.. old, Finding("NEW-MED", Severity.Medium)])).AnalysisId;
    }

    private async Task<FindingsPage> GetFindingsAsync(Guid analysisId, string query)
    {
        using var client = server.CreateClient(bearerToken: null);
        return (await client.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysisId}/findings{query}", Ct))!;
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, Severity severity) => new(
        ruleId,
        FindingKind.Sca,
        severity,
        $"Problem {ruleId}",
        "package-lock.json",
        Line: null,
        Fingerprint.Compute(ruleId, "package-lock.json", "npm:pkg", null).Value,
        HelpUri: null);
}
