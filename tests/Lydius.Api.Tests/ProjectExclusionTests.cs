using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>The paths a project leaves out of the analysis and of coverage (ADR 0060).</summary>
public sealed class ProjectExclusionTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly UploadedFinding InSource = Finding("csharp/sql-injection", Severity.High, "src/Orders.cs");
    private static readonly UploadedFinding InSamples = Finding("csharp/weak-hash", Severity.High, "samples/Demo/Hash.cs");
    private static readonly UploadedFinding Generated = Finding("csharp/weak-hash", Severity.High, "src/Api/Client.Designer.cs");

    [Fact]
    public async Task Projects_start_without_exclusions()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        using var cli = server.CreateClient(token);

        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        var forCli = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;

        Assert.Empty(detail.AnalysisExclusions!);
        Assert.Empty(detail.CoverageExclusions!);
        Assert.Empty(forCli.AnalysisExclusions!);
        Assert.Empty(forCli.CoverageExclusions!);
    }

    [Fact]
    public async Task Admins_set_exclusions_and_the_cli_reads_them()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}",
            new
            {
                analysisExclusions = (string[])[" samples/** ", "./docs\\**", "", "# a comment", "samples/**"],
                coverageExclusions = (string[])["**/Migrations/**"],
            },
            Ct);
        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        using var cli = server.CreateClient(token);
        var forCli = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["samples/**", "docs/**"], detail.AnalysisExclusions);
        Assert.Equal(["**/Migrations/**"], detail.CoverageExclusions);
        Assert.Equal(["samples/**", "docs/**"], forCli.AnalysisExclusions);
        Assert.Equal(["**/Migrations/**"], forCli.CoverageExclusions);

        // Other fields leave them alone; an empty list clears them.
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "https://example.com/repo" }, Ct);
        Assert.Equal(2, (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.AnalysisExclusions!.Count);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { analysisExclusions = Array.Empty<string>() }, Ct);
        var cleared = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;
        Assert.Empty(cleared.AnalysisExclusions!);
        Assert.Equal(["**/Migrations/**"], cleared.CoverageExclusions);
    }

    [Theory]
    [InlineData("analysisExclusions", "../outside/**", "points outside the repository")]
    [InlineData("coverageExclusions", "src/../../x", "points outside the repository")]
    public async Task Invalid_exclusions_are_rejected(string field, string pattern, string error)
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new Dictionary<string, string[]> { [field] = [pattern] }, Ct);
        using var cli = server.CreateClient(token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains(field, body, StringComparison.Ordinal);
        Assert.Contains(error, body, StringComparison.Ordinal);
        Assert.Empty((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.AnalysisExclusions!);
    }

    [Fact]
    public async Task Too_many_exclusions_are_rejected()
    {
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}", new { analysisExclusions = Enumerable.Range(0, 201).Select(i => $"dir{i}/**").ToArray() }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Findings_in_excluded_paths_are_dropped_without_fixing_their_issues()
    {
        var (id, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, "a1a1a1a", null, InSource, InSamples, Generated);
        await ExcludeAsync(id, "samples/", "*.Designer.cs");

        // An older CLI still sends every finding.
        var second = await UploadAsync(token, "b2b2b2b", null, InSource, InSamples, Generated);
        var third = await UploadAsync(token, "c3c3c3c", null, InSource);

        Assert.Equal((0, 1, 0), (second.NewIssues, second.ExistingIssues, second.FixedIssues));
        Assert.Equal((0, 1, 0), (third.NewIssues, third.ExistingIssues, third.FixedIssues));
        await using var db = server.Database.CreateDbContext();
        Assert.Equal(
            [InSource.Fingerprint],
            await db.Findings.Where(f => f.AnalysisId == second.AnalysisId).Select(f => f.Fingerprint).ToListAsync(Ct));
        var issues = await db.Issues.Where(i => i.ProjectId == id).ToListAsync(Ct);
        Assert.Equal(3, issues.Count);
        Assert.All(issues, i => Assert.Equal(IssueStatus.Open, i.Status));
        Assert.All(issues.Where(i => i.Fingerprint != InSource.Fingerprint), i => Assert.Equal(first.AnalysisId, i.LastSeenAnalysisId));

        // Taken back in, their findings are not new.
        await ExcludeAsync(id);
        var fourth = await UploadAsync(token, "d4d4d4d", null, InSource, InSamples, Generated);
        Assert.Equal((0, 3, 0), (fourth.NewIssues, fourth.ExistingIssues, fourth.FixedIssues));
    }

    [Fact]
    public async Task Excluded_findings_of_the_baseline_are_not_listed_as_fixed()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "a1a1a1a", null, InSource, InSamples);
        await ExcludeAsync(id, "samples/**");

        var result = await UploadAsync(token, "b2b2b2b", null, InSource);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var fixedList = (await admin.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{result.AnalysisId}/fixed", Ct))!;

        Assert.Equal(0, result.FixedIssues);
        Assert.Empty(fixedList.Items);
    }

    [Fact]
    public async Task Coverage_of_excluded_paths_is_left_out()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}",
            new { analysisExclusions = (string[])["samples/**"], coverageExclusions = (string[])["**/Migrations/**"] },
            Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // An older CLI still sends the coverage of every file: 1 of 2 lines in src, none in the excluded files.
        var coverage = new UploadedCoverage(
        [
            new("src/Orders.cs", [[1, 1], [2, 0]]),
            new("src/Data/Migrations/Initial.cs", [[1, 0], [2, 0], [3, 0]]),
            new("samples/Demo/Hash.cs", [[1, 0]]),
        ]);
        var result = await UploadAsync(token, "a1a1a1a", coverage, InSource);

        Assert.Equal((2, 1), (result.Coverage!.CoverableLines, result.Coverage.CoveredLines));
    }

    [Fact]
    public async Task Coverage_with_every_file_excluded_is_no_coverage()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { coverageExclusions = (string[])["**"] }, Ct);

        var result = await UploadAsync(token, "a1a1a1a", new UploadedCoverage([new("src/Orders.cs", [[1, 1]])]), InSource);

        Assert.Null(result.Coverage);
    }

    private async Task ExcludeAsync(Guid id, params string[] patterns)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { analysisExclusions = patterns }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string commit, UploadedCoverage? coverage, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", commit, findings, [], Coverage: coverage), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, Severity severity, string path) => new(
        ruleId,
        FindingKind.Sast,
        severity,
        $"Problem {ruleId}",
        path,
        Line: null,
        Fingerprint.Compute(ruleId, path, null, ruleId).Value,
        HelpUri: null);
}
