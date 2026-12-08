using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>The code that fixed an issue: sent back with the upload, uploaded by the CLI, shown by the dashboard (ADR 0040).</summary>
public sealed class FixSnippetTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Before = "class Hashing\n{\n    byte[] Hash(byte[] b) => MD5.HashData(b);\n}";

    private const string After = "class Hashing\n{\n    byte[] Hash(byte[] b) => SHA256.HashData(b);\n}";

    [Fact]
    public async Task The_upload_sends_back_the_code_of_what_it_fixed_and_the_dashboard_shows_the_fix()
    {
        var (_, token) = await server.CreateProjectAsync();
        var first = await server.UploadAsync(token, "main", "a1a1a1a",
            Code("csharp/weak-hash", "src/Hashing.cs", 3, Before),
            Code("csharp/kept", "src/Kept.cs", 1, "kept"),
            DashboardData.Finding("NO-CODE", Severity.High),
            Code("secret/aws", "appsettings.json", 2, "{\n  \"key\": \"****\"\n}") with { Kind = FindingKind.Secret });
        var second = await server.UploadAsync(token, "main", "b2b2b2b", Code("csharp/kept", "src/Kept.cs", 1, "kept"));

        Assert.Empty(first.FixedCode ?? []);
        Assert.Equal(3, second.FixedIssues);
        var fixedCode = Assert.Single(second.FixedCode!);
        Assert.Equal(("csharp/weak-hash", "src/Hashing.cs", 3, 1, Before), (fixedCode.RuleId, fixedCode.FilePath, fixedCode.Line, fixedCode.Snippet.StartLine, fixedCode.Snippet.Text));

        using var reader = await server.ReaderAsync();
        var pending = (await reader.GetFromJsonAsync<FixedFindingDetail>($"/api/analyses/{second.AnalysisId}/fixed/{fixedCode.FindingId}", Ct))!;
        Assert.False(pending.FixUploaded);
        Assert.Null(pending.After);
        Assert.Equal(Before, pending.Before!.Text);

        using var cli = server.CreateClient(token);
        var stored = await cli.PostAsJsonAsync(
            $"/api/analyses/{second.AnalysisId}/fixes",
            new FixesUploadRequest([new UploadedFix(fixedCode.FindingId, new CodeSnippet(1, After))]),
            Ct);
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        Assert.Equal(1, (await stored.Content.ReadFromJsonAsync<FixesUploadResponse>(Ct))!.Stored);

        var detail = (await reader.GetFromJsonAsync<FixedFindingDetail>($"/api/analyses/{second.AnalysisId}/fixed/{fixedCode.FindingId}", Ct))!;
        Assert.True(detail.FixUploaded);
        Assert.False(detail.FileRemoved);
        Assert.Equal((1, Before), (detail.Before!.StartLine, detail.Before.Text));
        Assert.Equal((1, After), (detail.After!.StartLine, detail.After.Text));
        Assert.Equal(("csharp/weak-hash", 3), (detail.Finding.RuleId, detail.Finding.Line));
        Assert.Equal((second.AnalysisId, first.AnalysisId), (detail.Analysis.Id, detail.BaselineAnalysisId));

        // A retry replaces the fix.
        var removed = await cli.PostAsJsonAsync(
            $"/api/analyses/{second.AnalysisId}/fixes",
            new FixesUploadRequest([new UploadedFix(fixedCode.FindingId, null, FileRemoved: true)]),
            Ct);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        detail = (await reader.GetFromJsonAsync<FixedFindingDetail>($"/api/analyses/{second.AnalysisId}/fixed/{fixedCode.FindingId}", Ct))!;
        Assert.True(detail.FileRemoved);
        Assert.Null(detail.After);
    }

    [Fact]
    public async Task Only_fixed_findings_with_code_take_a_fix()
    {
        var (_, token) = await server.CreateProjectAsync();
        await server.UploadAsync(token, "main", "a1a1a1a",
            Code("csharp/weak-hash", "src/Hashing.cs", 3, Before),
            Code("csharp/kept", "src/Kept.cs", 1, "kept"),
            Code("secret/aws", "appsettings.json", 2, "\"****\"") with { Kind = FindingKind.Secret });
        var second = await server.UploadAsync(token, "main", "b2b2b2b", Code("csharp/kept", "src/Kept.cs", 1, "kept"));
        var baseline = await BaselineFindingIdsAsync(second.AnalysisId);

        using var cli = server.CreateClient(token);
        foreach (var ruleId in new[] { "csharp/kept", "secret/aws" })
        {
            var response = await cli.PostAsJsonAsync(
                $"/api/analyses/{second.AnalysisId}/fixes", new FixesUploadRequest([new UploadedFix(baseline[ruleId], new CodeSnippet(1, "x"))]), Ct);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, ruleId);
        }

        UploadedFix[][] invalid =
        [
            [],
            [new UploadedFix(baseline["csharp/weak-hash"], null)],
            [new UploadedFix(baseline["csharp/weak-hash"], new CodeSnippet(1, "x"), FileRemoved: true)],
            [new UploadedFix(baseline["csharp/weak-hash"], new CodeSnippet(0, "x"))],
            [new UploadedFix(baseline["csharp/weak-hash"], new CodeSnippet(1, new string('x', CodeSnippet.MaxLength + 1)))],
            [new UploadedFix(baseline["csharp/weak-hash"], new CodeSnippet(1, "x")), new UploadedFix(baseline["csharp/weak-hash"], new CodeSnippet(1, "y"))],
        ];
        foreach (var fixes in invalid)
        {
            var response = await cli.PostAsJsonAsync($"/api/analyses/{second.AnalysisId}/fixes", new FixesUploadRequest(fixes), Ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        using var reader = await server.ReaderAsync();
        var stillReported = await reader.GetAsync(new Uri($"/api/analyses/{second.AnalysisId}/fixed/{baseline["csharp/kept"]}", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, stillReported.StatusCode);
        var notInBaseline = await reader.GetAsync(new Uri($"/api/analyses/{second.AnalysisId}/fixed/{long.MaxValue}", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, notInBaseline.StatusCode);
    }

    [Fact]
    public async Task Fixes_reach_only_the_tokens_project_and_need_its_token()
    {
        var (_, token) = await server.CreateProjectAsync();
        var (_, otherToken) = await server.CreateProjectAsync();
        await server.UploadAsync(token, "main", "a1a1a1a", Code("csharp/weak-hash", "src/Hashing.cs", 3, Before));
        var second = await server.UploadAsync(token, "main", "b2b2b2b");
        var body = new FixesUploadRequest([new UploadedFix(second.FixedCode![0].FindingId, new CodeSnippet(1, After))]);
        var path = $"/api/analyses/{second.AnalysisId}/fixes";

        using var other = server.CreateClient(otherToken);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path, body, Ct)).StatusCode);
        using var anonymous = server.CreateClient(bearerToken: null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(path, body, Ct)).StatusCode);

        var detailPath = new Uri($"/api/analyses/{second.AnalysisId}/fixed/{second.FixedCode[0].FindingId}", UriKind.Relative);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(detailPath, Ct)).StatusCode);
        using var project = server.CreateClient(token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await project.GetAsync(detailPath, Ct)).StatusCode);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(detailPath, Ct)).StatusCode);
    }

    private async Task<Dictionary<string, long>> BaselineFindingIdsAsync(Guid analysisId)
    {
        using var reader = await server.ReaderAsync();
        var analysis = (await reader.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{analysisId}", Ct))!;
        var page = (await reader.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysis.Analysis.BaselineAnalysisId}/findings?pageSize=100", Ct))!;
        return page.Items.ToDictionary(f => f.RuleId, f => f.Id);
    }

    private static UploadedFinding Code(string ruleId, string path, int line, string snippet) => new(
        ruleId,
        FindingKind.Sast,
        Severity.Medium,
        $"Problem {ruleId}",
        path,
        line,
        Fingerprint.Compute(ruleId, path, null, snippet).Value,
        HelpUri: null,
        Snippet: new CodeSnippet(1, snippet));
}
