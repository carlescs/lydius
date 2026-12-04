using System.Net;
using System.Net.Http.Json;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>Uploads and readers for the dashboard's read tests.</summary>
internal static class DashboardData
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Uploads an analysis of <paramref name="branch"/> with the project's token.</summary>
    public static async Task<AnalysisUploadResponse> UploadAsync(
        this LydiusTestServer server, string token, string branch, string commit, params UploadedFinding[] findings)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(branch, commit, findings, []), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
    }

    /// <summary>A client signed in as a user who is not an admin: reading needs no more.</summary>
    public static async Task<HttpClient> ReaderAsync(this LydiusTestServer server) =>
        (await server.CreateSignedInUserAsync(isAdmin: false)).Client;

    /// <summary>A finding in <c>package-lock.json</c> whose fingerprint follows its rule id.</summary>
    public static UploadedFinding Finding(string ruleId, Severity severity, FindingKind kind = FindingKind.Sca) => new(
        ruleId,
        kind,
        severity,
        $"Problem {ruleId}",
        "package-lock.json",
        Line: null,
        Fingerprint.Compute(ruleId, "package-lock.json", "npm:pkg", null).Value,
        HelpUri: null);

    /// <summary>Moves an analysis <paramref name="days"/> into the past.</summary>
    public static async Task BackdateAsync(this LydiusTestServer server, Guid analysisId, int days)
    {
        await using var db = server.Database.CreateDbContext();
        var analysis = await db.Analyses.SingleAsync(a => a.Id == analysisId, Ct);
        analysis.CreatedAt = analysis.CreatedAt.AddDays(-days);
        await db.SaveChangesAsync(Ct);
    }
}
