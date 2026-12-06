using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>The rule catalog and the rules a project turns off (ADR 0020).</summary>
public sealed class ProjectRuleTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly UploadedFinding WeakHash = Finding("csharp/weak-hash", FindingKind.Sast, Severity.Medium, "Hash.cs");
    private static readonly UploadedFinding SqlInjection = Finding("csharp/sql-injection", FindingKind.Sast, Severity.High, "Orders.cs");
    private static readonly UploadedFinding Advisory = Finding("GHSA-aaaa-bbbb-cccc", FindingKind.Sca, Severity.Critical, "package-lock.json");

    [Fact]
    public async Task Lists_the_catalog_for_signed_in_readers_only()
    {
        using var anonymous = server.CreateClient(bearerToken: null);
        using var reader = server.CreateClient(LydiusTestServer.AdminKey);

        var rules = (await reader.GetFromJsonAsync<List<RuleDefinition>>("/api/rules", Ct))!;

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/rules", UriKind.Relative), Ct)).StatusCode);
        Assert.Equal(RuleCatalog.All.Select(r => r.Id), rules.Select(r => r.Id));
        var weakHash = rules.Single(r => r.Id == "csharp/weak-hash");
        Assert.Equal((FindingKind.Sast, Severity.Medium), (weakHash.Kind, weakHash.Severity));
    }

    [Fact]
    public async Task Admins_turn_rules_off_and_on_again()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}", new { disabledRules = (string[])["secret/jwt", "csharp/weak-hash", "secret/jwt"] }, Ct);
        var detail = await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);
        using var cli = server.CreateClient(token);
        var forCli = await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["csharp/weak-hash", "secret/jwt"], detail!.DisabledRules);
        Assert.Equal(["csharp/weak-hash", "secret/jwt"], forCli!.DisabledRules);

        // Other fields leave the rules alone; an empty list turns every rule on.
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "https://example.com/repo" }, Ct);
        Assert.Equal(2, (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.DisabledRules.Count);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { disabledRules = Array.Empty<string>() }, Ct);
        Assert.Empty((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.DisabledRules);
    }

    [Fact]
    public async Task Unknown_rules_are_rejected()
    {
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { disabledRules = (string[])["csharp/no-such-rule"] }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("csharp/no-such-rule", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Projects_start_with_the_default_cyclomatic_complexity_maximum()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        using var cli = server.CreateClient(token);

        var detail = await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);
        var forCli = await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct);

        Assert.Equal(ComplexityLimits.Default, detail!.MaxCyclomaticComplexity);
        Assert.Equal(ComplexityLimits.Default, forCli!.MaxCyclomaticComplexity);
    }

    [Fact]
    public async Task Admins_set_the_cyclomatic_complexity_maximum_per_project()
    {
        var (id, token) = await server.CreateProjectAsync();
        var (otherId, otherToken) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { maxCyclomaticComplexity = 25 }, Ct);
        using var cli = server.CreateClient(token);
        using var otherCli = server.CreateClient(otherToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(25, (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.MaxCyclomaticComplexity);
        Assert.Equal(25, (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.MaxCyclomaticComplexity);
        Assert.Equal(ComplexityLimits.Default, (await otherCli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.MaxCyclomaticComplexity);
        Assert.NotEqual(otherId, id);

        // Other fields leave it alone.
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { disabledRules = (string[])["secret/jwt"] }, Ct);
        Assert.Equal(25, (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.MaxCyclomaticComplexity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(ComplexityLimits.Maximum + 1)]
    public async Task Out_of_range_cyclomatic_complexity_maximums_are_rejected(int maximum)
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { maxCyclomaticComplexity = maximum }, Ct);
        using var cli = server.CreateClient(token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("maxCyclomaticComplexity", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(ComplexityLimits.Default, (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.MaxCyclomaticComplexity);
    }

    [Fact]
    public async Task Project_rules_need_a_project_token()
    {
        using var anonymous = server.CreateClient(bearerToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/project/rules", UriKind.Relative), Ct)).StatusCode);
    }

    [Fact]
    public async Task Findings_of_rules_turned_off_are_dropped_without_fixing_their_issues()
    {
        var (id, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, "a1a1a1a", WeakHash, SqlInjection, Advisory);
        await DisableAsync(id, "csharp/weak-hash", RuleCatalog.VulnerableDependencyId);

        // An older CLI still sends every finding.
        var second = await UploadAsync(token, "b2b2b2b", WeakHash, SqlInjection, Advisory);
        var third = await UploadAsync(token, "c3c3c3c", SqlInjection);

        Assert.Equal((0, 1, 0), (second.NewIssues, second.ExistingIssues, second.FixedIssues));
        Assert.Equal((0, 1, 0), (third.NewIssues, third.ExistingIssues, third.FixedIssues));
        await using var db = server.Database.CreateDbContext();
        Assert.Equal(
            [SqlInjection.Fingerprint],
            await db.Findings.Where(f => f.AnalysisId == second.AnalysisId).Select(f => f.Fingerprint).ToListAsync(Ct));
        var issues = await db.Issues.Where(i => i.ProjectId == id).ToListAsync(Ct);
        Assert.Equal(3, issues.Count);
        Assert.All(issues, i => Assert.Equal(IssueStatus.Open, i.Status));
        Assert.All(issues.Where(i => i.Fingerprint != SqlInjection.Fingerprint), i => Assert.Equal(first.AnalysisId, i.LastSeenAnalysisId));
    }

    [Fact]
    public async Task Findings_of_a_rule_turned_on_again_are_not_new()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "a1a1a1a", SqlInjection, Advisory);
        await DisableAsync(id, RuleCatalog.VulnerableDependencyId);
        await UploadAsync(token, "b2b2b2b", SqlInjection);
        await DisableAsync(id);

        var result = await UploadAsync(token, "c3c3c3c", SqlInjection, Advisory);

        Assert.Equal(GateStatus.Passed, result.Gate);
        Assert.Equal((0, 2, 0), (result.NewIssues, result.ExistingIssues, result.FixedIssues));
    }

    [Fact]
    public async Task Findings_of_rules_turned_off_while_fixed_are_not_counted_as_fixed()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "a1a1a1a", WeakHash, SqlInjection);
        await DisableAsync(id, "csharp/sql-injection");

        var result = await UploadAsync(token, "b2b2b2b", WeakHash);

        Assert.Equal((0, 1, 0), (result.NewIssues, result.ExistingIssues, result.FixedIssues));
    }

    private async Task DisableAsync(Guid id, params string[] rules)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { disabledRules = rules }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, FindingKind kind, Severity severity, string path) => new(
        ruleId,
        kind,
        severity,
        $"Problem {ruleId}",
        path,
        Line: null,
        Fingerprint.Compute(ruleId, path, null, ruleId).Value,
        HelpUri: null);
}
