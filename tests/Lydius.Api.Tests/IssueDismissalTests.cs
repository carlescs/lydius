using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>Dismissing issues as false positive or won't fix, and reopening them, from the dashboard (ADR 0032).</summary>
public sealed class IssueDismissalTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly UploadedFinding WeakHash = Finding("csharp/weak-hash", Severity.Medium, "src/Hash.cs");
    private static readonly UploadedFinding SqlInjection = Finding("csharp/sql-injection", Severity.High, "src/Orders.cs");

    [Fact]
    public async Task Users_dismiss_and_reopen_a_finding()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysis = await UploadAsync(token, "main", "a1a1a1a", WeakHash, SqlInjection);
        var (userId, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var findingId = await FindingIdAsync(user, analysis.AnalysisId, SqlInjection.RuleId);

        var response = await user.PutAsJsonAsync(DismissalUrl(analysis.AnalysisId, findingId), new { reason = "FalsePositive", comment = "  Input is a constant.  " }, Ct);
        var dismissal = await response.Content.ReadFromJsonAsync<IssueDismissal>(Ct);
        var dismissed = await user.GetFromJsonAsync<FindingDetail>($"/api/analyses/{analysis.AnalysisId}/findings/{findingId}", Ct);
        var page = await user.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysis.AnalysisId}/findings", Ct);
        var hidden = await user.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysis.AnalysisId}/findings?dismissed=false", Ct);
        var only = await user.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysis.AnalysisId}/findings?dismissed=true", Ct);
        using var cli = server.CreateClient(token);
        var open = await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct);

        string userName;
        await using (var db = server.Database.CreateDbContext())
        {
            userName = await db.Users.Where(u => u.Id == userId).Select(u => u.UserName).SingleAsync(Ct);
        }

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((DismissalReason.FalsePositive, "Input is a constant.", userName), (dismissal!.Reason, dismissal.Comment, dismissal.By));
        Assert.Equal(dismissal, dismissed!.Finding.Dismissal);
        Assert.Equal(dismissal, page!.Items.Single(f => f.Id == findingId).Dismissal);
        Assert.Null(page.Items.Single(f => f.Id != findingId).Dismissal);
        Assert.Equal((2, 1), (page.Facets.Total, page.Facets.DismissedCount));
        Assert.Equal([WeakHash.RuleId], hidden!.Items.Select(f => f.RuleId));
        Assert.Equal([SqlInjection.RuleId], only!.Items.Select(f => f.RuleId));
        Assert.Equal([WeakHash.RuleId], open!.Items.Select(i => i.RuleId));

        var reopen = await user.DeleteAsync(new Uri(DismissalUrl(analysis.AnalysisId, findingId), UriKind.Relative), Ct);
        var reopened = await user.GetFromJsonAsync<FindingDetail>($"/api/analyses/{analysis.AnalysisId}/findings/{findingId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, reopen.StatusCode);
        Assert.Null(reopened!.Finding.Dismissal);
        await using var after = server.Database.CreateDbContext();
        var issue = await after.Issues.SingleAsync(i => i.Fingerprint == SqlInjection.Fingerprint && i.FirstSeenAnalysisId == analysis.AnalysisId, Ct);
        Assert.Equal((IssueStatus.Open, null, null), (issue.Status, issue.DismissedBy, issue.DismissalComment));
    }

    [Fact]
    public async Task A_dismissed_issue_does_not_fail_the_gate_and_stays_dismissed_where_it_is_merged()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash);
        var feature = await UploadAsync(token, "feature/x", "b2b2b2b", WeakHash, SqlInjection);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findingId = await FindingIdAsync(admin, feature.AnalysisId, SqlInjection.RuleId);

        var response = await admin.PutAsJsonAsync(DismissalUrl(feature.AnalysisId, findingId), new { reason = "WontFix" }, Ct);
        var rescan = await UploadAsync(token, "feature/x", "c3c3c3c", WeakHash, SqlInjection);
        var merged = await UploadAsync(token, "main", "d4d4d4d", WeakHash, SqlInjection);

        Assert.Equal(GateStatus.Failed, feature.Gate);
        var dismissal = await response.Content.ReadFromJsonAsync<IssueDismissal>(Ct);
        Assert.Equal((DismissalReason.WontFix, null, "admin key"), (dismissal!.Reason, dismissal.Comment, dismissal.By));
        Assert.Equal(GateStatus.Passed, rescan.Gate);
        Assert.Equal(GateStatus.Passed, merged.Gate);
        Assert.Equal((0, 1, 1), (merged.NewIssues, merged.ExistingIssues, merged.DismissedIssues));
        var onMain = await admin.GetFromJsonAsync<FindingsPage>($"/api/analyses/{merged.AnalysisId}/findings?dismissed=true", Ct);
        Assert.Equal(DismissalReason.WontFix, onMain!.Items.Single().Dismissal?.Reason);
    }

    [Fact]
    public async Task A_dismissal_shows_in_every_scan_of_every_branch_and_reopening_clears_it_everywhere()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        var main = await UploadAsync(token, "main", "a1a1a1a", WeakHash, SqlInjection);
        var feature = await UploadAsync(token, "feature/x", "b2b2b2b", WeakHash, SqlInjection);
        var later = await UploadAsync(token, "main", "c3c3c3c", WeakHash, SqlInjection);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findingId = await FindingIdAsync(admin, feature.AnalysisId, SqlInjection.RuleId);

        await admin.PutAsJsonAsync(DismissalUrl(feature.AnalysisId, findingId), new { reason = "FalsePositive", comment = "Constant." }, Ct);
        var dismissed = await DismissalsAsync(admin, main.AnalysisId, feature.AnalysisId, later.AnalysisId);
        await admin.DeleteAsync(new Uri(DismissalUrl(feature.AnalysisId, findingId), UriKind.Relative), Ct);
        var reopened = await DismissalsAsync(admin, main.AnalysisId, feature.AnalysisId, later.AnalysisId);

        Assert.All(dismissed, d => Assert.Equal((DismissalReason.FalsePositive, "Constant."), (d?.Reason, d?.Comment)));
        Assert.All(reopened, Assert.Null);
        await using var db = server.Database.CreateDbContext();
        Assert.All(await db.Issues.Where(i => i.ProjectId == projectId && i.Fingerprint == SqlInjection.Fingerprint).ToListAsync(Ct),
            i => Assert.Equal(IssueStatus.Open, i.Status));
    }

    [Fact]
    public async Task Dismissed_issues_stop_counting_in_every_analysis_and_count_again_when_reopened()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", WeakHash);
        var feature = await UploadAsync(token, "feature/x", "b2b2b2b", WeakHash, SqlInjection);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findingId = await FindingIdAsync(admin, feature.AnalysisId, SqlInjection.RuleId);
        var branchId = (await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{feature.AnalysisId}", Ct))!.Analysis.BranchId;

        await admin.PutAsJsonAsync(DismissalUrl(feature.AnalysisId, findingId), new { reason = "WontFix" }, Ct);
        var dismissed = (await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{feature.AnalysisId}", Ct))!.Analysis;
        var facets = (await admin.GetFromJsonAsync<FindingsPage>($"/api/analyses/{feature.AnalysisId}/findings", Ct))!.Facets;
        var trend = await admin.GetFromJsonAsync<List<TrendPoint>>($"/api/branches/{branchId}/trend", Ct);
        await admin.DeleteAsync(new Uri(DismissalUrl(feature.AnalysisId, findingId), UriKind.Relative), Ct);
        var reopened = (await admin.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{feature.AnalysisId}", Ct))!.Analysis;

        Assert.Equal((GateStatus.Failed, 1, 1, 0), (feature.Gate, feature.NewIssues, feature.ExistingIssues, feature.DismissedIssues));
        Assert.Equal((GateStatus.Passed, 0, 1, 1), (dismissed.Gate, dismissed.NewIssues, dismissed.ExistingIssues, dismissed.DismissedIssues));
        Assert.Equal("No new critical or high issues.", dismissed.GateReason);
        Assert.Equal((2, 1, 0), (facets.Total, facets.DismissedCount, facets.NewCount));
        Assert.Equal([Severity.Medium], facets.Severities.Select(c => c.Severity));
        Assert.Equal([WeakHash.RuleId], facets.Rules.Select(r => r.RuleId));
        Assert.Equal([Severity.Medium], Assert.Single(trend!).Severities.Select(c => c.Severity));
        Assert.Equal((GateStatus.Failed, 1, 1, 0), (reopened.Gate, reopened.NewIssues, reopened.ExistingIssues, reopened.DismissedIssues));
        Assert.Equal(feature.GateReason, reopened.GateReason);
    }

    [Fact]
    public async Task The_overview_leaves_dismissed_findings_out()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        var main = await UploadAsync(token, "main", "a1a1a1a", WeakHash, SqlInjection);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findingId = await FindingIdAsync(admin, main.AnalysisId, SqlInjection.RuleId);

        await admin.PutAsJsonAsync(DismissalUrl(main.AnalysisId, findingId), new { reason = "FalsePositive" }, Ct);
        var overview = await admin.GetFromJsonAsync<Overview>("/api/overview", Ct);

        var health = overview!.Projects.Single(p => p.Id == projectId);
        Assert.Equal([new SeverityCount(Severity.Medium, 1)], health.Severities.Where(c => c.Count > 0));
        Assert.Equal((1, 1), (health.LatestMainAnalysis!.ExistingIssues, health.LatestMainAnalysis.DismissedIssues));
    }

    [Fact]
    public async Task Reopening_an_issue_that_is_gone_marks_it_fixed()
    {
        var (_, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, "main", "a1a1a1a", WeakHash, SqlInjection);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var findingId = await FindingIdAsync(admin, first.AnalysisId, SqlInjection.RuleId);
        await admin.PutAsJsonAsync(DismissalUrl(first.AnalysisId, findingId), new { reason = "FalsePositive" }, Ct);
        var second = await UploadAsync(token, "main", "b2b2b2b", WeakHash);

        var reopen = await admin.DeleteAsync(new Uri(DismissalUrl(first.AnalysisId, findingId), UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.NoContent, reopen.StatusCode);
        await using var db = server.Database.CreateDbContext();
        var issue = await db.Issues.SingleAsync(i => i.Fingerprint == SqlInjection.Fingerprint && i.FirstSeenAnalysisId == first.AnalysisId, Ct);
        Assert.Equal((IssueStatus.Fixed, (Guid?)second.AnalysisId), (issue.Status, issue.FixedInAnalysisId));
    }

    [Fact]
    public async Task Requests_are_validated()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysis = await UploadAsync(token, "main", "a1a1a1a", SqlInjection);
        var other = await UploadAsync((await server.CreateProjectAsync()).Token, "main", "b2b2b2b", SqlInjection);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var findingId = await FindingIdAsync(user, analysis.AnalysisId, SqlInjection.RuleId);
        using var anonymous = server.CreateClient(bearerToken: null);
        using var cli = server.CreateClient(token);

        var noReason = await user.PutAsJsonAsync(DismissalUrl(analysis.AnalysisId, findingId), new { comment = "x" }, Ct);
        var badReason = await user.PutAsJsonAsync(DismissalUrl(analysis.AnalysisId, findingId), new { reason = "Fixed" }, Ct);
        var longComment = await user.PutAsJsonAsync(
            DismissalUrl(analysis.AnalysisId, findingId), new { reason = "WontFix", comment = new string('c', Issue.MaxDismissalCommentLength + 1) }, Ct);
        var wrongAnalysis = await user.PutAsJsonAsync(DismissalUrl(other.AnalysisId, findingId), new { reason = "WontFix" }, Ct);
        var signedOut = await anonymous.PutAsJsonAsync(DismissalUrl(analysis.AnalysisId, findingId), new { reason = "WontFix" }, Ct);
        var projectToken = await cli.PutAsJsonAsync(DismissalUrl(analysis.AnalysisId, findingId), new { reason = "WontFix" }, Ct);

        Assert.Equal(
            (HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.NotFound, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized),
            (noReason.StatusCode, badReason.StatusCode, longComment.StatusCode, wrongAnalysis.StatusCode, signedOut.StatusCode, projectToken.StatusCode));
        await using var db = server.Database.CreateDbContext();
        Assert.Equal(IssueStatus.Open, await db.Issues.Where(i => i.LastSeenAnalysisId == analysis.AnalysisId).Select(i => i.Status).SingleAsync(Ct));
    }

    /// <summary>The dismissal of the SQL injection finding in each analysis.</summary>
    private static async Task<List<IssueDismissal?>> DismissalsAsync(HttpClient client, params Guid[] analysisIds)
    {
        var dismissals = new List<IssueDismissal?>();
        foreach (var id in analysisIds)
        {
            var page = await client.GetFromJsonAsync<FindingsPage>($"/api/analyses/{id}/findings", Ct);
            dismissals.Add(page!.Items.Single(f => f.RuleId == SqlInjection.RuleId).Dismissal);
        }

        return dismissals;
    }

    private static string DismissalUrl(Guid analysisId, long findingId) => $"/api/analyses/{analysisId}/findings/{findingId}/dismissal";

    private static async Task<long> FindingIdAsync(HttpClient client, Guid analysisId, string ruleId) =>
        (await client.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysisId}/findings", Ct))!.Items.Single(f => f.RuleId == ruleId).Id;

    private async Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    private static UploadedFinding Finding(string ruleId, Severity severity, string path) => new(
        ruleId, FindingKind.Sast, severity, $"Problem {ruleId}", path, 3, Fingerprint.Compute(ruleId, path, null, ruleId).Value, HelpUri: null);
}
