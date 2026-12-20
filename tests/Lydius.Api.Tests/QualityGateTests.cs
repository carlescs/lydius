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
    private static readonly UploadedFinding CodeG = new(
        "csharp/sql-injection",
        FindingKind.Sast,
        Severity.High,
        "Problem G",
        "src/Repo.cs",
        Line: 3,
        Fingerprint.Compute("csharp/sql-injection", "src/Repo.cs", "Repo.Run", "query").Value,
        HelpUri: null);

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
                Assert.Equal("1 new medium or higher issue.", afterChange.GateReason);

                using var admin = server.CreateClient(LydiusTestServer.AdminKey);
                var historical = await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{beforeChange.AnalysisId}", Ct);
                Assert.Equal(GateStatus.Passed, historical!.Analysis.Gate);
            });
    }

    [Fact]
    public async Task Conditions_count_code_issues_and_dependency_advisories_separately()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Code),
                new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 1, QualityGateCategory.Advisories),
            ]));
        await UploadAsync(token, "main", "a1a1a1a");

        // One new high advisory is within its limit of 1, and does not count as a code issue.
        var advisoryOnly = await UploadAsync(token, "main", "b2b2b2b", HighB);
        Assert.Equal(GateStatus.Passed, advisoryOnly.Gate);
        Assert.Equal((1, 1), (advisoryOnly.NewIssues, advisoryOnly.AdvisoryNewIssues));

        // A new high code issue fails the code condition; the advisory stays within its limit.
        var withCode = await UploadAsync(token, "main", "c3c3c3c", HighB, CodeG);
        Assert.Equal(GateStatus.Failed, withCode.Gate);
        Assert.Equal("1 new critical or high code issue.", withCode.GateReason);
        Assert.Equal((1, 0), (withCode.NewIssues, withCode.AdvisoryNewIssues));
        Assert.Equal((1, 1), (withCode.ExistingIssues, withCode.AdvisoryExistingIssues));

        // Two new high advisories exceed the advisory limit.
        var twoAdvisories = await UploadAsync(token, "main", "d4d4d4d", HighB, HighC, Finding("H", Severity.High));
        Assert.Equal(GateStatus.Failed, twoAdvisories.Gate);
        Assert.Equal("2 new critical or high dependency advisories (max 1).", twoAdvisories.GateReason);
    }

    [Fact]
    public async Task Conditions_count_security_hotspots_separately_from_code_issues()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Code),
                new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 1, QualityGateCategory.Hotspots),
            ]));
        await UploadAsync(token, "main", "a1a1a1a");

        var fp1 = Fingerprint.Compute("csharp/weak-hash", "src/A.cs", null, "MD5").Value;
        var fp2 = Fingerprint.Compute("csharp/insecure-random", "src/B.cs", null, "Random").Value;
        var fp3 = Fingerprint.Compute("csharp/permissive-cors", "src/C.cs", null, "AllowAnyOrigin").Value;

        // A new security hotspot counts toward Hotspots (within limit of 1), not Code.
        var hotspotOnly = await UploadAsync(
            token,
            "main",
            "b2b2b2b",
            new UploadedFinding("csharp/weak-hash", FindingKind.Sast, Severity.Medium, "MD5", "src/A.cs", 1, fp1, null, IsSecurityHotspot: true));
        Assert.Equal(GateStatus.Passed, hotspotOnly.Gate);
        Assert.Equal((1, 1), (hotspotOnly.NewIssues, hotspotOnly.HotspotNewIssues));

        // Two new security hotspots exceed the Hotspots limit of 1.
        var twoHotspots = await UploadAsync(
            token,
            "main",
            "c3c3c3c",
            new UploadedFinding("csharp/weak-hash", FindingKind.Sast, Severity.Medium, "MD5", "src/A.cs", 1, fp1, null, IsSecurityHotspot: true),
            new UploadedFinding("csharp/insecure-random", FindingKind.Sast, Severity.Medium, "Random", "src/B.cs", 2, fp2, null, IsSecurityHotspot: true),
            new UploadedFinding("csharp/permissive-cors", FindingKind.Sast, Severity.Medium, "AllowAnyOrigin", "src/C.cs", 3, fp3, null, IsSecurityHotspot: true));
        Assert.Equal(GateStatus.Failed, twoHotspots.Gate);
        Assert.Equal("2 new medium or higher security hotspots (max 1).", twoHotspots.GateReason);
        Assert.Equal((2, 2), (twoHotspots.NewIssues, twoHotspots.HotspotNewIssues));
        Assert.Equal((1, 1), (twoHotspots.ExistingIssues, twoHotspots.HotspotExistingIssues));

        // Listing hotspots vs code issues separates them.
        using var reader = server.CreateClient(LydiusTestServer.AdminKey);
        var hotspotsPage = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{twoHotspots.AnalysisId}/findings?kind=Sast&kind=Secret&hotspot=true", Ct))!;
        Assert.Equal(3, hotspotsPage.Total);
        var codePage = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{twoHotspots.AnalysisId}/findings?kind=Sast&kind=Secret&hotspot=false", Ct))!;
        Assert.Equal(0, codePage.Total);
    }

    [Fact]
    public async Task Quality_gate_can_gate_code_smells_independently_from_code_issues()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.Low, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Code),
                new(QualityGateScope.New, Severity.Low, QualityGateSeverityMatch.AtOrAbove, 1, QualityGateCategory.CodeSmells),
            ]));
        await UploadAsync(token, "main", "a1a1a1a");

        var fp1 = Fingerprint.Compute("csharp/empty-statement", "src/A.cs", null, ";").Value;
        var fp2 = Fingerprint.Compute("csharp/useless-catch", "src/B.cs", null, "throw;").Value;
        var fp3 = Fingerprint.Compute("csharp/collapsible-if", "src/C.cs", null, "if (b)").Value;

        // A new code smell counts toward CodeSmells (within limit of 1), not Code.
        var smellOnly = await UploadAsync(
            token,
            "main",
            "b2b2b2b",
            new UploadedFinding("csharp/empty-statement", FindingKind.Sast, Severity.Low, "Empty statement", "src/A.cs", 1, fp1, null, IsCodeSmell: true));
        Assert.Equal(GateStatus.Passed, smellOnly.Gate);
        Assert.Equal((1, 1), (smellOnly.NewIssues, smellOnly.CodeSmellNewIssues));

        // Two new code smells exceed the CodeSmells limit of 1.
        var twoSmells = await UploadAsync(
            token,
            "main",
            "c3c3c3c",
            new UploadedFinding("csharp/empty-statement", FindingKind.Sast, Severity.Low, "Empty statement", "src/A.cs", 1, fp1, null, IsCodeSmell: true),
            new UploadedFinding("csharp/useless-catch", FindingKind.Sast, Severity.Low, "Useless catch", "src/B.cs", 2, fp2, null, IsCodeSmell: true),
            new UploadedFinding("csharp/collapsible-if", FindingKind.Sast, Severity.Low, "Collapsible if", "src/C.cs", 3, fp3, null, IsCodeSmell: true));
        Assert.Equal(GateStatus.Failed, twoSmells.Gate);
        Assert.Equal("2 new low or higher code smells (max 1).", twoSmells.GateReason);
        Assert.Equal((2, 2), (twoSmells.NewIssues, twoSmells.CodeSmellNewIssues));
        Assert.Equal((1, 1), (twoSmells.ExistingIssues, twoSmells.CodeSmellExistingIssues));

        // Listing code smells vs code issues separates them.
        using var reader = server.CreateClient(LydiusTestServer.AdminKey);
        var smellsPage = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{twoSmells.AnalysisId}/findings?kind=Sast&kind=Secret&codeSmell=true", Ct))!;
        Assert.Equal(3, smellsPage.Total);
        var codePage = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{twoSmells.AnalysisId}/findings?kind=Sast&kind=Secret&codeSmell=false", Ct))!;
        Assert.Equal(0, codePage.Total);
    }

    [Fact]
    public async Task Lists_the_blocking_issues_of_the_conditions_an_analysis_failed()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await SetProjectGateAsync(
            projectId,
            new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Code),
                new(QualityGateScope.Open, Severity.Critical, QualityGateSeverityMatch.Exact, 0, QualityGateCategory.Advisories),
                new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.Exact, 5),
            ]));
        await UploadAsync(token, "main", "a1a1a1a", CriticalA, MediumD);

        // The new high code issue and the existing critical advisory block; the new medium advisory is within its limit.
        var failed = await UploadAsync(token, "main", "b2b2b2b", CriticalA, MediumD, MediumE, CodeG);
        Assert.Equal(GateStatus.Failed, failed.Gate);

        using var reader = server.CreateClient(LydiusTestServer.AdminKey);
        var detail = (await reader.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{failed.AnalysisId}", Ct))!;
        Assert.Collection(
            detail.Analysis.GateFailures!,
            code =>
            {
                Assert.Equal((QualityGateScope.New, QualityGateCategory.Code, 1, 0), (code.Scope, code.Category, code.Count, code.MaxIssues));
                Assert.Equal([Severity.Critical, Severity.High], code.Severities);
            },
            advisory =>
            {
                Assert.Equal((QualityGateScope.Open, QualityGateCategory.Advisories, 1), (advisory.Scope, advisory.Category, advisory.Count));
                Assert.Equal([Severity.Critical], advisory.Severities);
            });

        var blocking = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{failed.AnalysisId}/findings?blocking=true", Ct))!;
        Assert.Equal(["A", "csharp/sql-injection"], blocking.Items.Select(f => f.RuleId).Order(StringComparer.Ordinal));
        Assert.Equal(2, blocking.Total);

        // With the code kinds only, as on the dashboard's findings tab.
        var code = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{failed.AnalysisId}/findings?blocking=true&kind=Sast&kind=Secret", Ct))!;
        Assert.Equal(["csharp/sql-injection"], code.Items.Select(f => f.RuleId));

        // A passing analysis has no blocking issues.
        var passed = await UploadAsync(token, "main", "c3c3c3c", MediumD);
        var none = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{passed.AnalysisId}/findings?blocking=true", Ct))!;
        Assert.Equal(GateStatus.Passed, passed.Gate);
        Assert.Empty(none.Items);
    }

    [Fact]
    public void Rejects_a_duplicate_condition_only_within_the_same_category()
    {
        var both = new QualityGatePolicy(
        [
            new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Code),
            new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0, QualityGateCategory.Advisories),
        ]);
        Assert.Null(QualityGatePolicyValidator.Validate(both));

        var duplicate = new QualityGatePolicy([both.Conditions[0], both.Conditions[0] with { MaxIssues = 3 }]);
        Assert.NotNull(QualityGatePolicyValidator.Validate(duplicate));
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
                Assert.Equal("Within limit: max 1 new high issue.", overridden.GateReason);

                // Clear override -> inherits global (fail on low or higher).
                await ClearProjectGateAsync(projectId);

                var reverted = await UploadAsync(token, "main", "c3c3c3c", LowF, HighB, MediumD);
                Assert.Equal(GateStatus.Failed, reverted.Gate);
                Assert.Equal("1 new low or higher issue.", reverted.GateReason);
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
        Assert.Equal("2 open high issues (max 1); 2 new medium issues (max 1).", failed.GateReason);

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
        Assert.Equal("1 open critical issue.", first.GateReason);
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
        Assert.Equal("1 open medium or higher issue.", reopened.Analysis.GateReason);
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
