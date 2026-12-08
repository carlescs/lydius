using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>Global and per-project configurable quality gate evaluation.</summary>
public sealed class QualityGateTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly UploadedFinding CriticalA = Finding("A", Severity.Critical);
    private static readonly UploadedFinding HighB = Finding("B", Severity.High);
    private static readonly UploadedFinding HighC = Finding("C", Severity.High);
    private static readonly UploadedFinding MediumD = Finding("D", Severity.Medium);
    private static readonly UploadedFinding MediumE = Finding("E", Severity.Medium);
    private static readonly UploadedFinding LowF = Finding("F", Severity.Low);

    [Fact]
    public async Task Global_quality_gate_applies_to_future_analyses_without_altering_history()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a");
        var beforeChange = await UploadAsync(token, "main", "b2b2b2b", MediumD);
        Assert.Equal(GateStatus.Passed, beforeChange.Gate);

        await WithGlobalGateAsync(
            new QualityGatePolicy([new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 0)]),
            async () =>
            {
                var afterChange = await UploadAsync(token, "main", "c3c3c3c", MediumD, MediumE);
                Assert.Equal(GateStatus.Failed, afterChange.Gate);
                Assert.Equal("1 new medium or higher issue(s).", afterChange.GateReason);

                using var admin = server.CreateClient(LydiusTestServer.AdminKey);
                var historical = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{beforeChange.AnalysisId}", Ct);
                Assert.Equal(GateStatus.Passed, historical!.Analysis.Gate);
            });
    }

    [Fact]
    public async Task Project_override_takes_precedence_over_global_and_clearing_reverts()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a");

        await WithGlobalGateAsync(
            new QualityGatePolicy([new(QualityGateScope.New, Severity.Low, QualityGateSeverityMatch.AtOrAbove, 0)]),
            async () =>
            {
                // Override allows up to 1 new high issue and ignores low/medium.
                await SetProjectGateAsync(
                    projectId,
                    new QualityGatePolicy([new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.Exact, 1)]));

                var overridden = await UploadAsync(token, "main", "b2b2b2b", LowF, HighB);
                Assert.Equal(GateStatus.Passed, overridden.Gate);
                Assert.Equal("Within limit: max 1 new high issue(s).", overridden.GateReason);

                // Clear override -> inherits global (fail on low or higher).
                await ClearProjectGateAsync(projectId);

                var reverted = await UploadAsync(token, "main", "c3c3c3c", LowF, HighB, MediumD);
                Assert.Equal(GateStatus.Failed, reverted.Gate);
                Assert.Equal("1 new low or higher issue(s).", reverted.GateReason);
            });
    }

    [Fact]
    public async Task Evaluates_multiple_conditions_across_new_and_open_issues()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.Critical, QualityGateSeverityMatch.Exact, 0),
                new(QualityGateScope.Open, Severity.High, QualityGateSeverityMatch.Exact, 1),
                new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.Exact, 1),
            ]));

        // First scan: 1 open High (within max 1), Critical = 0 -> passes.
        var baseline = await UploadAsync(token, "main", "a1a1a1a", HighB);
        Assert.Equal(GateStatus.Passed, baseline.Gate);
        Assert.Equal("First analysis: baseline established, all open-issue conditions passed.", baseline.GateReason);

        // Second scan: 1 existing High + 1 new High = 2 open High (max 1), 2 new Medium (max 1) -> fails both.
        var failed = await UploadAsync(token, "main", "b2b2b2b", HighB, HighC, MediumD, MediumE);
        Assert.Equal(GateStatus.Failed, failed.Gate);
        Assert.Equal("2 open high issue(s) (max 1); 2 new medium issue(s) (max 1).", failed.GateReason);

        // Third scan: remove HighC and MediumE, add nothing new -> 1 open High, 0 new Critical, 0 new Medium -> passes.
        var passed = await UploadAsync(token, "main", "c3c3c3c", HighB, MediumD);
        Assert.Equal(GateStatus.Passed, passed.Gate);
        Assert.Equal("All 3 quality gate conditions passed.", passed.GateReason);
    }

    [Fact]
    public async Task Empty_policy_always_passes()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(projectId, new QualityGatePolicy([]));
        await UploadAsync(token, "main", "a1a1a1a");

        var second = await UploadAsync(token, "main", "b2b2b2b", CriticalA, HighB);

        Assert.Equal(GateStatus.Passed, second.Gate);
        Assert.Equal("No quality gate conditions configured.", second.GateReason);
    }

    [Fact]
    public async Task Open_issue_condition_can_fail_the_first_analysis()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy([new(QualityGateScope.Open, Severity.Critical, QualityGateSeverityMatch.Exact, 0)]));

        var first = await UploadAsync(token, "main", "a1a1a1a", CriticalA);

        Assert.Equal(GateStatus.Failed, first.Gate);
        Assert.Equal("1 open critical issue(s).", first.GateReason);
    }

    [Fact]
    public async Task Dismissing_and_reopening_uses_the_projects_effective_quality_gate()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy([new(QualityGateScope.Open, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 0)]));

        var first = await UploadAsync(token, "main", "a1a1a1a", MediumD);
        Assert.Equal(GateStatus.Failed, first.Gate);

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findings = await admin.GetFromJsonAsync<FindingsPage>($"/api/analyses/{first.AnalysisId}/findings", Ct);
        var findingId = findings!.Items.Single().Id;

        await admin.PutAsJsonAsync($"/api/analyses/{first.AnalysisId}/findings/{findingId}/dismissal", new { reason = "WontFix" }, Ct);
        var dismissed = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{first.AnalysisId}", Ct);
        Assert.Equal(GateStatus.Passed, dismissed!.Analysis.Gate);

        await admin.DeleteAsync(new Uri($"/api/analyses/{first.AnalysisId}/findings/{findingId}/dismissal", UriKind.Relative), Ct);
        var reopened = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{first.AnalysisId}", Ct);
        Assert.Equal(GateStatus.Failed, reopened!.Analysis.Gate);
        Assert.Equal("1 open medium or higher issue(s).", reopened.Analysis.GateReason);
    }

    private async Task WithGlobalGateAsync(QualityGatePolicy policy, Func<Task> action)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var update = await admin.PatchAsJsonAsync("/api/admin/settings", new { qualityGate = policy }, Ct);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        try
        {
            await action();
        }
        finally
        {
            var restore = await admin.PatchAsJsonAsync("/api/admin/settings", new { qualityGate = QualityGatePolicy.Default }, Ct);
            Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        }
    }

    private async Task SetProjectGateAsync(Guid projectId, QualityGatePolicy policy)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{projectId}", new { qualityGate = policy }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task ClearProjectGateAsync(Guid projectId)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{projectId}", new { clearQualityGate = true }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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
        Fingerprint.Compute(ruleId, "package-lock.json", $"npm:{ruleId}", null).Value,
        HelpUri: null);
}
