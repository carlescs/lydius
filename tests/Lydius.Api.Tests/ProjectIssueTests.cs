using System.Net;
using System.Net.Http.Json;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>A project token reads its own project's open issues (ADR 0030).</summary>
public sealed class ProjectIssueTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly UploadedFinding WeakHash = Finding("csharp/weak-hash", FindingKind.Sast, Severity.Medium, "src/Hash.cs", 3);
    private static readonly UploadedFinding SqlInjection = Finding("csharp/sql-injection", FindingKind.Sast, Severity.High, "src/Api/Orders.cs", 12) with
    {
        EndLine = 13,
        Snippet = new CodeSnippet(10, "a\nb\nvar sql = \"select \" + input;\ndb.Run(sql);"),
    };

    private static readonly UploadedFinding Advisory = Finding("GHSA-aaaa-bbbb-cccc", FindingKind.Sca, Severity.Critical, "package-lock.json", null) with
    {
        DependencyPaths = [[new PackageRef("express", "4.0.0"), new PackageRef("qs", "1.0.0")]],
    };

    [Fact]
    public async Task Lists_the_latest_main_analysis_new_and_severe_first()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash, Advisory);
        var latest = await UploadAsync(token, "main", "b2b2b2b", WeakHash, Advisory, SqlInjection);
        await UploadAsync(token, "feature/x", "c3c3c3c", WeakHash);
        using var cli = server.CreateClient(token);

        var issues = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct))!;

        Assert.Equal((latest.AnalysisId, "main", "b2b2b2b", GateStatus.Failed), (issues.Analysis.Id, issues.Analysis.Branch, issues.Analysis.CommitSha, issues.Analysis.Gate));
        Assert.Equal(new Uri($"http://localhost/analyses/{latest.AnalysisId}"), issues.Analysis.Url);
        Assert.Equal((3, 1, ProjectIssuesResponse.DefaultPageSize), (issues.Total, issues.Page, issues.PageSize));
        Assert.Equal(["csharp/sql-injection", "GHSA-aaaa-bbbb-cccc", "csharp/weak-hash"], issues.Items.Select(i => i.RuleId));
        var sql = issues.Items[0];
        Assert.Equal((true, Severity.High, "src/Api/Orders.cs", 12, 13), (sql.IsNew, sql.Severity, sql.FilePath, sql.Line, sql.EndLine));
        Assert.Equal(SqlInjection.Fingerprint, sql.Fingerprint);
    }

    [Fact]
    public async Task Filters_by_branch_severity_kind_rule_path_and_new()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash);
        await UploadAsync(token, "main", "b2b2b2b", WeakHash, Advisory, SqlInjection);
        await UploadAsync(token, "feature/x", "c3c3c3c", WeakHash);
        using var cli = server.CreateClient(token);

        async Task<IEnumerable<string>> RulesAsync(string query) =>
            (await cli.GetFromJsonAsync<ProjectIssuesResponse>($"/api/project/issues?{query}", Ct))!.Items.Select(i => i.RuleId);

        Assert.Equal(["csharp/weak-hash"], await RulesAsync("branch=feature%2Fx"));
        Assert.Equal(["GHSA-aaaa-bbbb-cccc", "csharp/sql-injection"], await RulesAsync("severity=High&severity=Critical"));
        Assert.Equal(["GHSA-aaaa-bbbb-cccc"], await RulesAsync("kind=Sca"));
        Assert.Equal(["csharp/weak-hash"], await RulesAsync("ruleId=csharp%2Fweak-hash"));
        Assert.Equal(["csharp/sql-injection"], await RulesAsync("path=src%2FApi%2F"));
        Assert.Equal(["GHSA-aaaa-bbbb-cccc", "csharp/sql-injection"], await RulesAsync("newOnly=true"));
    }

    [Fact]
    public async Task Pages_through_the_issues()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash, Advisory, SqlInjection);
        using var cli = server.CreateClient(token);

        var second = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues?page=2&pageSize=2", Ct))!;
        var clamped = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues?pageSize=100000", Ct))!;

        Assert.Equal((3, 2, 2), (second.Total, second.Page, second.PageSize));
        Assert.Equal(["csharp/weak-hash"], second.Items.Select(i => i.RuleId));
        Assert.Equal(ProjectIssuesResponse.MaxPageSize, clamped.PageSize);
    }

    [Fact]
    public async Task Leaves_out_issues_triaged_as_false_positive_or_wont_fix()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash, Advisory, SqlInjection);
        await using (var db = server.Database.CreateDbContext())
        {
            await db.Issues.Where(i => i.ProjectId == id && i.Fingerprint == WeakHash.Fingerprint)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, IssueStatus.FalsePositive), Ct);
            await db.Issues.Where(i => i.ProjectId == id && i.Fingerprint == Advisory.Fingerprint)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, IssueStatus.WontFix), Ct);
        }

        using var cli = server.CreateClient(token);
        var issues = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct))!;

        Assert.Equal(["csharp/sql-injection"], issues.Items.Select(i => i.RuleId));
        Assert.Equal(1, issues.Total);
    }

    [Fact]
    public async Task Answers_404_until_the_branch_has_an_analysis()
    {
        var (_, token) = await server.CreateProjectAsync(mainBranch: "develop");
        using var cli = server.CreateClient(token);

        var main = await cli.GetAsync(new Uri("/api/project/issues", UriKind.Relative), Ct);
        var branch = await cli.GetAsync(new Uri("/api/project/issues?branch=feature%2Fx", UriKind.Relative), Ct);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (main.StatusCode, branch.StatusCode));
        Assert.Contains("main branch has no analysis yet", await main.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Contains("Branch 'feature/x' has no analysis yet", await branch.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_one_issue_with_its_code_and_dependency_paths()
    {
        var (_, token) = await server.CreateProjectAsync();
        var complexity = new ComplexityBreakdown(3, 1, [new("if", 11, 5), new("?:", 12, 9)]);
        var withComplexity = SqlInjection with { Complexity = complexity };
        var analysis = await UploadAsync(token, "main", "a1a1a1a", Advisory, withComplexity);
        using var cli = server.CreateClient(token);
        var items = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct))!.Items;

        var sql = (await cli.GetFromJsonAsync<ProjectIssueDetail>($"/api/project/issues/{items.Single(i => i.Kind == FindingKind.Sast).Id}", Ct))!;
        var advisory = (await cli.GetFromJsonAsync<ProjectIssueDetail>($"/api/project/issues/{items.Single(i => i.Kind == FindingKind.Sca).Id}", Ct))!;

        Assert.Equal(SqlInjection.Snippet, sql.Snippet);
        Assert.Equal(complexity, sql.Complexity);
        Assert.Empty(sql.DependencyPaths);
        Assert.Equal(analysis.AnalysisId, sql.Analysis.Id);
        Assert.Equal(new Uri($"http://localhost/analyses/{analysis.AnalysisId}/findings/{sql.Issue.Id}"), sql.Url);
        Assert.Null(advisory.Snippet);
        Assert.Null(advisory.Complexity);
        Assert.Equal("express@4.0.0 > qs@1.0.0", string.Join(" > ", advisory.DependencyPaths.Single()));
    }

    [Fact]
    public async Task Tokens_read_only_their_own_project()
    {
        var (_, mine) = await server.CreateProjectAsync();
        var (_, theirs) = await server.CreateProjectAsync();
        await UploadAsync(theirs, "main", "a1a1a1a", SqlInjection);
        using var them = server.CreateClient(theirs);
        var theirIssue = (await them.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct))!.Items.Single();
        using var me = server.CreateClient(mine);

        var list = await me.GetAsync(new Uri("/api/project/issues", UriKind.Relative), Ct);
        var detail = await me.GetAsync(new Uri($"/api/project/issues/{theirIssue.Id}", UriKind.Relative), Ct);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (list.StatusCode, detail.StatusCode));
    }

    [Fact]
    public async Task Need_a_project_token()
    {
        using var anonymous = server.CreateClient(bearerToken: null);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/project/issues", UriKind.Relative), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/project/issues/1", UriKind.Relative), Ct)).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await admin.GetAsync(new Uri("/api/project/issues", UriKind.Relative), Ct)).StatusCode);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, FindingKind kind, Severity severity, string path, int? line) => new(
        ruleId,
        kind,
        severity,
        $"Problem {ruleId}",
        path,
        line,
        Fingerprint.Compute(ruleId, path, null, ruleId).Value,
        HelpUri: null);
}
