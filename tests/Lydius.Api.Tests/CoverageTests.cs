using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>Uploading coverage, the baseline the CLI diffs against, coverage in the gate and summary, and its dashboard reads (ADR 0051).</summary>
public sealed class CoverageTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // 4 coverable lines, 2 covered; line 3 has 1 of 2 branches.
    private static readonly UploadedFileCoverage ServiceCs = new("src/Service.cs", [[1, 3], [2, 0], [3, 1, 2, 1], [9, 0]]);

    // 2 coverable lines, both covered.
    private static readonly UploadedFileCoverage UtilTs = new("web/util.ts", [[4, 1], [5, 7]]);

    [Fact]
    public async Task Stores_coverage_and_shows_it_in_the_dashboard()
    {
        var (_, token) = await server.CreateProjectAsync();

        var result = await UploadAsync(token, "main", "a1a1a1a", new UploadedCoverage([ServiceCs, UtilTs]));

        Assert.Equal(new CoverageTotals(6, 4, 2, 1), result.Coverage);
        Assert.Contains("Coverage: **66.7%** of 6 lines, 50% of 2 branches.", result.Summary, StringComparison.Ordinal);

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var detail = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{result.AnalysisId}", Ct);
        Assert.Equal(66.7, detail!.Analysis.Coverage!.LinePercent);

        var files = await admin.GetFromJsonAsync<CoverageFilesPage>($"/api/analyses/{result.AnalysisId}/coverage", Ct);
        Assert.False(files!.NewCodeKnown);
        Assert.Equal(["src/Service.cs", "web/util.ts"], files.Items.Select(f => f.Path)); // most uncovered first
        Assert.Equal(new CoverageFileItem("src/Service.cs", 4, 2, 2, 1, 0, 0), files.Items[0]);

        var filtered = await admin.GetFromJsonAsync<CoverageFilesPage>($"/api/analyses/{result.AnalysisId}/coverage?path=UTIL&sort=Path", Ct);
        Assert.Equal("web/util.ts", Assert.Single(filtered!.Items).Path);

        var file = await admin.GetFromJsonAsync<CoverageFileDetail>(
            $"/api/analyses/{result.AnalysisId}/coverage/file?path={Uri.EscapeDataString("src/Service.cs")}", Ct);
        Assert.Equal("2, 9", file!.Uncovered);
        Assert.Equal([3, 1, 2, 1], file.Lines[2]);

        var missing = await admin.GetAsync(new Uri($"/api/analyses/{result.AnalysisId}/coverage/file?path=nope.cs", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Analyses_without_coverage_have_none()
    {
        var (_, token) = await server.CreateProjectAsync();
        var result = await UploadAsync(token, "main", "a1a1a1a", coverage: null);

        Assert.Null(result.Coverage);
        Assert.DoesNotContain("Coverage", result.Summary, StringComparison.Ordinal);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var files = await admin.GetFromJsonAsync<CoverageFilesPage>($"/api/analyses/{result.AnalysisId}/coverage", Ct);
        Assert.Null(files!.Coverage);
        Assert.Empty(files.Items);
    }

    [Fact]
    public async Task Tells_the_cli_which_analysis_it_will_be_compared_with()
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);

        var none = await client.GetAsync(new Uri("/api/project/baseline?branch=main", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NoContent, none.StatusCode);

        var main = await UploadAsync(token, "main", "a1a1a1a", coverage: null);
        var feature = await UploadAsync(token, "feature", "b2b2b2b", coverage: null);

        Assert.Equal(new ProjectBaselineResponse(main.AnalysisId, "main", "a1a1a1a"), await BaselineAsync(client, "main"));
        Assert.Equal(new ProjectBaselineResponse(feature.AnalysisId, "feature", "b2b2b2b"), await BaselineAsync(client, "feature"));
        Assert.Equal(new ProjectBaselineResponse(main.AnalysisId, "main", "a1a1a1a"), await BaselineAsync(client, "new-branch"));
        Assert.Equal(new ProjectBaselineResponse(main.AnalysisId, "main", "a1a1a1a"), await BaselineAsync(client, "feature", "main"));

        var invalid = await client.GetAsync(new Uri("/api/project/baseline", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Counts_coverage_on_changed_lines_and_lists_those_not_covered()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", new UploadedCoverage([ServiceCs]));

        // Lines 1 and 2 changed (2 is not covered), 7 changed but is not coverable; util.ts is new and fully covered.
        var changed = new UploadedCoverage(
            [ServiceCs with { ChangedLines = [1, 2, 7] }, UtilTs with { ChangedLines = [4, 5] }],
            ChangesSince: "a1a1a1a");
        var result = await UploadAsync(token, "main", "b2b2b2b", changed);

        Assert.Equal(new CoverageTotals(6, 4, 2, 1, 4, 3, 0, 0), result.Coverage);
        Assert.Contains("new code: **75%** of 4 lines", result.Summary, StringComparison.Ordinal);
        Assert.Contains("Changed lines not covered by tests (1)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("| `src/Service.cs` | 2 |", result.Summary, StringComparison.Ordinal);

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var files = await admin.GetFromJsonAsync<CoverageFilesPage>($"/api/analyses/{result.AnalysisId}/coverage?newOnly=true&sort=New", Ct);
        Assert.True(files!.NewCodeKnown);
        Assert.Equal([("src/Service.cs", 2, 1), ("web/util.ts", 2, 2)], files.Items.Select(f => (f.Path, f.NewCoverableLines, f.NewCoveredLines)));
        var file = await admin.GetFromJsonAsync<CoverageFileDetail>(
            $"/api/analyses/{result.AnalysisId}/coverage/file?path={Uri.EscapeDataString("src/Service.cs")}", Ct);
        Assert.Equal([1, 2], file!.ChangedLines);
    }

    [Fact]
    public async Task Leaves_out_new_code_coverage_on_a_first_analysis()
    {
        var (_, token) = await server.CreateProjectAsync();

        var result = await UploadAsync(token, "main", "a1a1a1a", new UploadedCoverage([ServiceCs with { ChangedLines = [1] }], "0000000"));

        Assert.Null(result.Coverage!.NewCoverableLines);
    }

    [Fact]
    public async Task Coverage_conditions_fail_the_gate_below_their_minimum()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(projectId, new QualityGatePolicy(
            [new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0)],
            [new(CoverageScope.Overall, CoverageMetric.Lines, 80), new(CoverageScope.New, CoverageMetric.Lines, 70)]));

        // First analysis: no new code; overall 66.7% < 80%.
        var first = await UploadAsync(token, "main", "a1a1a1a", new UploadedCoverage([ServiceCs, UtilTs]));
        Assert.Equal(GateStatus.Failed, first.Gate);
        Assert.Equal("line coverage 66.7% (min 80%).", first.GateReason);

        // New code at 50% fails; overall at 11 of 12 lines passes.
        var big = new UploadedFileCoverage("src/Big.cs", [.. Enumerable.Range(1, 8).Select(l => new[] { l, 1 })]);
        var second = await UploadAsync(
            token, "main", "b2b2b2b", new UploadedCoverage([big, UtilTs, new("src/New.cs", [[1, 1], [2, 0]], [1, 2])], "a1a1a1a"));
        Assert.Equal(GateStatus.Failed, second.Gate);
        Assert.Equal("new-code line coverage 50% (min 70%).", second.GateReason);

        var good = await UploadAsync(token, "main", "c3c3c3c", new UploadedCoverage([UtilTs with { ChangedLines = [4] }], "b2b2b2b"));
        Assert.Equal(GateStatus.Passed, good.Gate);
        Assert.Equal("All 3 quality gate condition(s) passed.", good.GateReason);

        var unmeasured = await UploadAsync(token, "main", "d4d4d4d", coverage: null);
        Assert.Equal(GateStatus.Passed, unmeasured.Gate);
        Assert.Equal("All 1 quality gate condition(s) passed. Coverage not measured: no coverage report.", unmeasured.GateReason);
    }

    [Fact]
    public async Task Recounting_after_a_dismissal_keeps_coverage_failures()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(projectId, new QualityGatePolicy(
            [new(QualityGateScope.Open, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0)],
            [new(CoverageScope.Overall, CoverageMetric.Lines, 90)]));
        var finding = new UploadedFinding(
            "R", FindingKind.Sca, Severity.High, "Problem", "package-lock.json", null,
            Fingerprint.Compute("R", "package-lock.json", "npm:R", null).Value, null);
        var result = await UploadAsync(token, "main", "a1a1a1a", new UploadedCoverage([ServiceCs]), finding);
        Assert.Equal("1 open critical or high issue(s); line coverage 50% (min 90%).", result.GateReason);

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findings = await admin.GetFromJsonAsync<FindingsPage>($"/api/analyses/{result.AnalysisId}/findings", Ct);
        await admin.PutAsJsonAsync($"/api/analyses/{result.AnalysisId}/findings/{findings!.Items.Single().Id}/dismissal", new { reason = "WontFix" }, Ct);

        var detail = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{result.AnalysisId}", Ct);
        Assert.Equal(GateStatus.Failed, detail!.Analysis.Gate);
        Assert.Equal("line coverage 50% (min 90%).", detail.Analysis.GateReason);
    }

    [Theory]
    [MemberData(nameof(InvalidCoverage))]
    public async Task Rejects_malformed_coverage(UploadedCoverage coverage)
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", "a1a1a1a", [], [], Coverage: coverage), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public static TheoryData<UploadedCoverage> InvalidCoverage() => new(
        new UploadedCoverage([new("a.cs", [[2, 1], [1, 1]])]), // unsorted
        new UploadedCoverage([new("a.cs", [[0, 1]])]), // line 0
        new UploadedCoverage([new("a.cs", [[1, -1]])]), // negative hits
        new UploadedCoverage([new("a.cs", [[1, 1, 1, 2]])]), // more covered branches than branches
        new UploadedCoverage([new("a.cs", [[1, 1, 2]])]), // three numbers
        new UploadedCoverage([new("a.cs", [[1, 1]]), new("a.cs", [[1, 1]])]), // same path twice
        new UploadedCoverage([new("", [[1, 1]])]),
        new UploadedCoverage([new("a.cs", [[1, 1]], [0])]),
        new UploadedCoverage([], "not-a-sha"));

    [Fact]
    public async Task Validates_coverage_conditions()
    {
        var (projectId, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var tooHigh = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{projectId}",
            new { qualityGate = new QualityGatePolicy([], [new(CoverageScope.Overall, CoverageMetric.Lines, 120)]) },
            Ct);
        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);

        var duplicate = await admin.PatchAsJsonAsync(
            "/api/admin/settings",
            new { qualityGate = new QualityGatePolicy([], [new(CoverageScope.New, CoverageMetric.Branches, 50), new(CoverageScope.New, CoverageMetric.Branches, 60)]) },
            Ct);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        await SetProjectGateAsync(projectId, new QualityGatePolicy([], [new(CoverageScope.New, CoverageMetric.Lines, 80.04)]));
        var project = await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{projectId}", Ct);
        Assert.Equal(80.0, Assert.Single(project!.EffectiveQualityGate!.CoverageConditions).MinPercent);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(
        string token, string branch, string commit, UploadedCoverage? coverage, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, [], Coverage: coverage), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static async Task<ProjectBaselineResponse?> BaselineAsync(HttpClient client, string branch, string? target = null)
    {
        var url = $"/api/project/baseline?branch={Uri.EscapeDataString(branch)}" + (target is null ? string.Empty : $"&targetBranch={target}");
        return await client.GetFromJsonAsync<ProjectBaselineResponse>(url, Ct);
    }

    private async Task SetProjectGateAsync(Guid projectId, QualityGatePolicy policy)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{projectId}", new { qualityGate = policy }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
