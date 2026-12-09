using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Api.Settings;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>Severities given to rules server-wide and per project, and going back to the rules' own (ADR 0048).</summary>
public sealed class SeverityOverrideTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private const string WeakHashRule = "csharp/weak-hash"; // Medium by default

    private const string SqlInjectionRule = "csharp/sql-injection"; // High by default

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Server_wide_overrides_apply_to_every_project_until_reset()
    {
        await SetGlobalAsync(new() { [WeakHashRule] = Severity.High });
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        using var cli = server.CreateClient(token);

        var settings = (await admin.GetFromJsonAsync<ServerSettingsEndpoints.ServerSettingsResponse>("/api/admin/settings", Ct))!;
        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        var forCli = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;
        Assert.Equal(Severity.High, settings.SeverityOverrides[WeakHashRule]);
        Assert.Empty(detail.SeverityOverrides!);
        Assert.Equal(Severity.High, detail.DefaultSeverityOverrides![WeakHashRule]);
        Assert.Equal(Severity.High, forCli.SeverityOverrides![WeakHashRule]);

        // An older CLI reports the plugin's severity: the server replaces it, and a new high issue fails the gate.
        await UploadAsync(token, "a1a1a1a");
        var raised = await UploadAsync(token, "b2b2b2b", Finding(WeakHashRule, Severity.Medium, "A.cs"));
        Assert.Equal(GateStatus.Failed, raised.Gate);
        Assert.Equal(Severity.High, await StoredSeverityAsync(raised.AnalysisId, "A.cs"));

        // Back to the rule's own severity.
        await SetGlobalAsync([]);
        Assert.Empty((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.SeverityOverrides!);
        var reset = await UploadAsync(token, "c3c3c3c", Finding(WeakHashRule, Severity.Medium, "A.cs"), Finding(WeakHashRule, Severity.Medium, "B.cs"));
        Assert.Equal(GateStatus.Passed, reset.Gate);
        Assert.Equal(Severity.Medium, await StoredSeverityAsync(reset.AnalysisId, "B.cs"));
    }

    [Fact]
    public async Task Project_overrides_win_and_fall_back_to_the_server_wide_ones()
    {
        await SetGlobalAsync(new() { [WeakHashRule] = Severity.High, [SqlInjectionRule] = Severity.Critical });
        var (id, token) = await server.CreateProjectAsync();
        using var cli = server.CreateClient(token);

        // The project lowers one rule and pins the other to its own severity, against the server-wide override.
        var saved = await SetProjectAsync(id, new() { [WeakHashRule] = Severity.Low, [SqlInjectionRule] = Severity.High });
        var forCli = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;
        Assert.Equal(2, saved.Count);
        Assert.Equal(Severity.Low, forCli.SeverityOverrides![WeakHashRule]);
        Assert.Equal(Severity.High, forCli.SeverityOverrides[SqlInjectionRule]);

        var analysis = await UploadAsync(token, "a1a1a1a", Finding(WeakHashRule, Severity.Medium, "A.cs"));
        Assert.Equal(Severity.Low, await StoredSeverityAsync(analysis.AnalysisId, "A.cs"));

        // Leaving a rule out inherits the server-wide override again.
        await SetProjectAsync(id, new() { [SqlInjectionRule] = Severity.High });
        forCli = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;
        Assert.Equal(Severity.High, forCli.SeverityOverrides![WeakHashRule]);

        // Other changes leave the overrides alone.
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "https://example.com/repo" }, Ct);
        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        Assert.Equal(Severity.High, Assert.Single(detail.SeverityOverrides!).Value);

        await SetGlobalAsync([]);
    }

    [Fact]
    public async Task Server_wide_overrides_equal_to_the_rule_severity_are_not_stored()
    {
        var settings = await SetGlobalAsync(new() { [WeakHashRule] = Severity.Medium, [SqlInjectionRule] = Severity.Low });

        Assert.Equal(Severity.Low, Assert.Single(settings).Value);
        await SetGlobalAsync([]);
    }

    [Fact]
    public async Task Other_settings_leave_the_server_wide_overrides_alone()
    {
        await SetGlobalAsync(new() { [WeakHashRule] = Severity.Info });
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = false }, Ct);
        var settings = (await response.Content.ReadFromJsonAsync<ServerSettingsEndpoints.ServerSettingsResponse>(Ct))!;

        Assert.Equal(Severity.Info, settings.SeverityOverrides[WeakHashRule]);
        await SetGlobalAsync([]);
    }

    [Theory]
    [InlineData("/api/admin/settings", RuleCatalog.VulnerableDependencyId, "High")]
    [InlineData("/api/admin/settings", "csharp/no-such-rule", "High")]
    [InlineData("/api/admin/projects/{id}", RuleCatalog.VulnerableDependencyId, "Low")]
    [InlineData("/api/admin/projects/{id}", "csharp/no-such-rule", "Low")]
    [InlineData("/api/admin/projects/{id}", WeakHashRule, "Severe")]
    public async Task Invalid_overrides_are_rejected(string path, string rule, string severity)
    {
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            path.Replace("{id}", id.ToString(), StringComparison.Ordinal),
            new { severityOverrides = new Dictionary<string, string> { [rule] = severity } },
            Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Dependency_advisories_keep_their_own_severity()
    {
        await SetGlobalAsync(new() { [WeakHashRule] = Severity.Critical });
        var (_, token) = await server.CreateProjectAsync();
        var advisory = new UploadedFinding(
            WeakHashRule, // an advisory id that happens to match a rule id is still an advisory
            FindingKind.Sca,
            Severity.Low,
            "Vulnerable package",
            "package-lock.json",
            Line: null,
            Fingerprint.Compute(WeakHashRule, "package-lock.json", null, "sca").Value,
            HelpUri: null);

        var analysis = await UploadAsync(token, "a1a1a1a", advisory);

        Assert.Equal(Severity.Low, await StoredSeverityAsync(analysis.AnalysisId, "package-lock.json"));
        await SetGlobalAsync([]);
    }

    private async Task<SeverityOverrides> SetGlobalAsync(Dictionary<string, Severity> overrides)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync("/api/admin/settings", new { severityOverrides = overrides }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServerSettingsEndpoints.ServerSettingsResponse>(Ct))!.SeverityOverrides;
    }

    private async Task<SeverityOverrides> SetProjectAsync(Guid id, Dictionary<string, Severity> overrides)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { severityOverrides = overrides }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Endpoints.AdminEndpoints.ProjectSettings>(Ct))!.SeverityOverrides!;
    }

    private async Task<Severity> StoredSeverityAsync(Guid analysisId, string path)
    {
        await using var db = server.Database.CreateDbContext();
        return await db.Findings.Where(f => f.AnalysisId == analysisId && f.FilePath == path).Select(f => f.Severity).SingleAsync(Ct);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", commit, findings, []), Ct);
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
