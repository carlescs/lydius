using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lydius.Api.Tests;

/// <summary>The rule catalog and the rules a project turns off (ADR 0020).</summary>
public sealed class ProjectRuleTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private const string ComplexityRule = "csharp/cyclomatic-complexity";

    private const string CognitiveRule = "csharp/cognitive-complexity";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Dictionary<string, Dictionary<string, int>> MaxSetting(int max) => new() { [ComplexityRule] = new() { ["max"] = max } };

    private static int? MaxOf(RuleSettings? settings, string rule = ComplexityRule) =>
        settings?.For(rule) is { } values && values.TryGetValue("max", out var max) ? max.GetInt32() : null;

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
        Assert.Equal(RuleCatalog.VulnerableDependencyId, rules[0].Id);
        Assert.Equal(1549, rules.Count); // the built-in advisories plus the first-party plugins' 371 C#, 85 Go, 517 Java, 14 secret, 440 TypeScript and 121 HTML/CSS rules
        var weakHash = rules.Single(r => r.Id == "csharp/weak-hash");
        Assert.Equal((FindingKind.Sast, Severity.Medium, "lydius.csharp"), (weakHash.Kind, weakHash.Severity, weakHash.PluginId));
        foreach (var rule in (string[])[ComplexityRule, CognitiveRule])
        {
            var max = Assert.Single(rules.Single(r => r.Id == rule).Parameters);
            Assert.Equal(("max", RuleParameterType.Integer, 15), (max.Name, max.Type, max.Default!.Value.GetInt32()));
        }
    }

    private string[] OffByDefault { get; } =
        [.. server.Services.GetRequiredService<IRuleRegistry>().All.Where(r => !r.EnabledByDefault).Select(r => r.Id).Order(StringComparer.Ordinal)];

    /// <summary>Rule states as a client sends them.</summary>
    private static Dictionary<string, string> States(params (string Rule, string State)[] states) =>
        states.ToDictionary(s => s.Rule, s => s.State);

    /// <summary>The rules off by default, plus <paramref name="also"/> and less <paramref name="but"/>, sorted.</summary>
    private string[] Off(string[]? also = null, string[]? but = null) =>
        [.. OffByDefault.Concat(also ?? []).Except(but ?? []).Distinct().Order(StringComparer.Ordinal)];

    private async Task<IReadOnlyList<string>> DisabledForCliAsync(string token)
    {
        using var cli = server.CreateClient(token);
        return (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.DisabledRules;
    }

    [Fact]
    public async Task Admins_turn_rules_off_and_on_again()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}", new { ruleStates = States(("secret/jwt", "Disabled"), ("csharp/weak-hash", "Disabled")) }, Ct);
        var detail = await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new RuleStates { ["csharp/weak-hash"] = RuleState.Disabled, ["secret/jwt"] = RuleState.Disabled }, detail!.RuleStates);
        Assert.Equal(Off(also: ["csharp/weak-hash", "secret/jwt"]), await DisabledForCliAsync(token));

        // Other fields leave the rules alone; an empty map inherits every rule again.
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "https://example.com/repo" }, Ct);
        Assert.Equal(2, (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.RuleStates.Count);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = States() }, Ct);
        Assert.Equal(OffByDefault, await DisabledForCliAsync(token));
    }

    [Fact]
    public async Task Rules_off_by_default_stay_off_until_a_project_turns_them_on()
    {
        var (id, token) = await server.CreateProjectAsync();
        var (_, otherToken) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var catalog = (await admin.GetFromJsonAsync<List<RuleDefinition>>("/api/rules", Ct))!;
        Assert.Equal(OffByDefault, catalog.Where(r => !r.EnabledByDefault).Select(r => r.Id).Order(StringComparer.Ordinal));
        Assert.Superset(
            new HashSet<string> { "csharp/high-coupling", "csharp/low-cohesion", "csharp/unsafe-code", "typescript/high-coupling", "typescript/low-cohesion" },
            OffByDefault.ToHashSet());

        // A new project chose nothing, and the CLI leaves those rules out.
        Assert.Empty((await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.RuleStates);
        Assert.Equal(OffByDefault, await DisabledForCliAsync(token));

        // Turning one on reaches that project only.
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = States(("csharp/low-cohesion", "Enabled")) }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Off(but: ["csharp/low-cohesion"]), await DisabledForCliAsync(token));
        Assert.Equal(OffByDefault, await DisabledForCliAsync(otherToken));

        // Its findings are kept once it is on, and dropped while it is off.
        var low = Finding("csharp/low-cohesion", FindingKind.Sast, Severity.Low, "Orders.cs");
        var coupling = Finding("csharp/high-coupling", FindingKind.Sast, Severity.Low, "Orders.cs");
        var turnedOn = await UploadAsync(token, "a1a1a1a", low, coupling);
        var leftOff = await UploadAsync(otherToken, "a1a1a1a", low, coupling);
        Assert.Equal(1, turnedOn.NewIssues + turnedOn.ExistingIssues);
        Assert.Equal(0, leftOff.NewIssues + leftOff.ExistingIssues);
    }

    [Fact]
    public async Task Server_wide_states_apply_to_projects_that_inherit()
    {
        var (inheriting, inheritingToken) = await server.CreateProjectAsync();
        var (pinned, pinnedToken) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{pinned}", new { ruleStates = States(("csharp/high-coupling", "Disabled"), ("secret/jwt", "Enabled")) }, Ct);

        try
        {
            // A state equal to the rule's own default is not stored.
            var response = await admin.PatchAsJsonAsync(
                "/api/admin/settings",
                new { ruleStates = States(("csharp/high-coupling", "Enabled"), ("csharp/low-cohesion", "Disabled"), ("secret/jwt", "Disabled")) },
                Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var expected = new RuleStates { ["csharp/high-coupling"] = RuleState.Enabled, ["secret/jwt"] = RuleState.Disabled };
            Assert.Equal(expected, (await response.Content.ReadFromJsonAsync<StatesOnly>(Ct))!.RuleStates);

            // Projects show the server-wide states they inherit; one that chose keeps its choice.
            var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{inheriting}", Ct))!;
            Assert.Equal(expected, detail.DefaultRuleStates);
            Assert.Empty(detail.RuleStates);
            Assert.Equal(Off(also: ["secret/jwt"], but: ["csharp/high-coupling"]), await DisabledForCliAsync(inheritingToken));
            Assert.Equal(OffByDefault, await DisabledForCliAsync(pinnedToken));

            var unknown = await admin.PatchAsJsonAsync("/api/admin/settings", new { ruleStates = States(("csharp/no-such-rule", "Enabled")) }, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        }
        finally
        {
            await admin.PatchAsJsonAsync("/api/admin/settings", new { ruleStates = States() }, Ct);
        }

        Assert.Equal(OffByDefault, await DisabledForCliAsync(inheritingToken));
    }

    private sealed record StatesOnly(RuleStates RuleStates);

    [Fact]
    public async Task Unknown_rules_are_rejected()
    {
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = States(("csharp/no-such-rule", "Disabled")) }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("csharp/no-such-rule", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Projects_start_without_rule_settings()
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        using var cli = server.CreateClient(token);

        var detail = await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);
        var forCli = await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct);

        Assert.Empty(detail!.RuleSettings);
        Assert.Empty(forCli!.RuleSettings!);
    }

    [Fact]
    public async Task Admins_set_rule_parameters_per_project()
    {
        var (id, token) = await server.CreateProjectAsync();
        var (_, otherToken) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}",
            new { ruleSettings = new Dictionary<string, Dictionary<string, object>> { [ComplexityRule] = new() { ["max"] = 25 }, [CognitiveRule] = new() { ["max"] = 30 } } },
            Ct);
        using var cli = server.CreateClient(token);
        using var otherCli = server.CreateClient(otherToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        var cliRules = (await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!;
        Assert.Equal((25, 30), (MaxOf(detail.RuleSettings), MaxOf(detail.RuleSettings, CognitiveRule)));
        Assert.Equal((25, 30), (MaxOf(cliRules.RuleSettings), MaxOf(cliRules.RuleSettings, CognitiveRule)));
        Assert.Null(MaxOf((await otherCli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.RuleSettings));

        // Other fields leave them alone; values equal to the defaults are not stored.
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = States(("secret/jwt", "Disabled")) }, Ct);
        Assert.Equal(25, MaxOf((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.RuleSettings));
        await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}",
            new { ruleSettings = new Dictionary<string, Dictionary<string, object>> { [ComplexityRule] = new() { ["max"] = 15 }, [CognitiveRule] = new() { ["max"] = 15 } } },
            Ct);
        Assert.Empty((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.RuleSettings!);
    }

    [Theory]
    [InlineData(CognitiveRule, "calculation", "\"Cognitive\"", "Unknown parameter.")]
    [InlineData(ComplexityRule, "max", "0", "Must be between 1 and 1000.")]
    [InlineData(ComplexityRule, "max", "1001", "Must be between 1 and 1000.")]
    [InlineData(ComplexityRule, "max", "\"high\"", "Must be a whole number.")]
    [InlineData(ComplexityRule, "other", "3", "Unknown parameter.")]
    [InlineData("csharp/no-such-rule", "max", "3", "Unknown rule.")]
    public async Task Invalid_rule_parameters_are_rejected(string rule, string parameter, string json, string error)
    {
        var (id, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}",
            new { ruleSettings = new Dictionary<string, Dictionary<string, JsonElement>> { [rule] = new() { [parameter] = JsonElement.Parse(json) } } },
            Ct);
        using var cli = server.CreateClient(token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(error, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Empty((await cli.GetFromJsonAsync<ProjectRulesResponse>("/api/project/rules", Ct))!.RuleSettings!);
    }

    [Fact]
    public async Task Settings_and_disabled_rules_of_plugins_that_are_not_loaded_are_kept()
    {
        var (id, _) = await server.CreateProjectAsync();
        await using (var db = server.Database.CreateDbContext())
        {
            var project = await db.Projects.SingleAsync(p => p.Id == id, Ct);
            project.RuleStates = new RuleStates { ["gone/rule"] = RuleState.Disabled };
            project.RuleSettings = new RuleSettings { ["gone/rule"] = new() { ["level"] = JsonElement.Parse("2") } };
            await db.SaveChangesAsync(Ct);
        }

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}", new { ruleStates = States(("secret/jwt", "Disabled")), ruleSettings = MaxSetting(20) }, Ct);
        var detail = (await admin.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new RuleStates { ["gone/rule"] = RuleState.Disabled, ["secret/jwt"] = RuleState.Disabled }, detail.RuleStates);
        Assert.Equal(2, detail.RuleSettings["gone/rule"]["level"].GetInt32());
        Assert.Equal(20, MaxOf(detail.RuleSettings));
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
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = rules.ToDictionary(r => r, _ => "Disabled") }, Ct);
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
