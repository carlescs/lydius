using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Lydius.Api.Users;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Lydius.Api.Tests;

/// <summary>Personal access tokens, the MCP switch and the MCP endpoint's tools (ADR 0031).</summary>
public sealed class McpTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly string[] HighOnly = ["High"];

    private static readonly UploadedFinding SqlInjection = new(
        "csharp/sql-injection",
        FindingKind.Sast,
        Severity.High,
        "SQL built from input",
        "src/Orders.cs",
        12,
        Fingerprint.Compute("csharp/sql-injection", "src/Orders.cs", null, "x").Value,
        HelpUri: null,
        Snippet: new CodeSnippet(11, "a\nvar sql = \"select \" + input;"));

    [Fact]
    public async Task Admins_turn_mcp_on_and_off()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);

        await using (var db = server.Database.CreateDbContext())
        {
            await db.ServerSettings.ExecuteDeleteAsync(Ct); // no row: the defaults
        }

        var initial = await admin.GetFromJsonAsync<Settings>("/api/admin/settings", Ct);
        var on = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = true }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var unchanged = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var forbidden = await user.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = false }, Ct);
        var off = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = false }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);

        Assert.False(initial!.McpEnabled);
        Assert.Equal(BranchWindowLimits.DefaultDays, initial.ActiveBranchWindowDays);
        Assert.Equal(RetentionLimits.DefaultDays, initial.AnalysisRetentionDays);
        Assert.Equal(QualityGatePolicy.Default.Conditions, initial.QualityGate.Conditions);
        Assert.True(on!.McpEnabled);
        Assert.True(unchanged!.McpEnabled);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.False(off!.McpEnabled);

        var windowUpdated = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { activeBranchWindowDays = 14 }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var windowZero = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { activeBranchWindowDays = 0 }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var invalidNeg = await admin.PatchAsJsonAsync("/api/admin/settings", new { activeBranchWindowDays = -1 }, Ct);
        var invalidTooHigh = await admin.PatchAsJsonAsync("/api/admin/settings", new { activeBranchWindowDays = BranchWindowLimits.MaximumDays + 1 }, Ct);
        await admin.PatchAsJsonAsync("/api/admin/settings", new { activeBranchWindowDays = BranchWindowLimits.DefaultDays }, Ct);

        Assert.Equal(14, windowUpdated!.ActiveBranchWindowDays);
        Assert.Equal(0, windowZero!.ActiveBranchWindowDays);
        Assert.Equal(HttpStatusCode.BadRequest, invalidNeg.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidTooHigh.StatusCode);

        var retentionUpdated = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { analysisRetentionDays = 180 }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var retentionZero = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { analysisRetentionDays = 0 }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var invalidRetentionNeg = await admin.PatchAsJsonAsync("/api/admin/settings", new { analysisRetentionDays = -1 }, Ct);
        var invalidRetentionTooHigh = await admin.PatchAsJsonAsync("/api/admin/settings", new { analysisRetentionDays = RetentionLimits.MaximumDays + 1 }, Ct);
        await admin.PatchAsJsonAsync("/api/admin/settings", new { analysisRetentionDays = RetentionLimits.DefaultDays }, Ct);

        Assert.Equal(180, retentionUpdated!.AnalysisRetentionDays);
        Assert.Equal(0, retentionZero!.AnalysisRetentionDays);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRetentionNeg.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRetentionTooHigh.StatusCode);

        var customGate = new QualityGatePolicy(
        [
            new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 0),
            new(QualityGateScope.Open, Severity.Critical, QualityGateSeverityMatch.Exact, 2),
        ]);
        var gateUpdated = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { qualityGate = customGate }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var gateEmpty = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { qualityGate = new QualityGatePolicy([]) }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        var invalidGateNeg = await admin.PatchAsJsonAsync("/api/admin/settings", new
        {
            qualityGate = new QualityGatePolicy([new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, -1)]),
        }, Ct);
        var invalidGateDup = await admin.PatchAsJsonAsync("/api/admin/settings", new
        {
            qualityGate = new QualityGatePolicy(
            [
                new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 0),
                new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, 1),
            ]),
        }, Ct);
        await admin.PatchAsJsonAsync("/api/admin/settings", new { qualityGate = QualityGatePolicy.Default }, Ct);

        Assert.Equal(customGate.Conditions, gateUpdated!.QualityGate.Conditions);
        Assert.Empty(gateEmpty!.QualityGate.Conditions);
        Assert.Equal(HttpStatusCode.BadRequest, invalidGateNeg.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidGateDup.StatusCode);

        await using (var db = server.Database.CreateDbContext())
        {
            await db.ServerSettings.ExecuteDeleteAsync(Ct);
        }

        var firstInsertZero = await (await admin.PatchAsJsonAsync(
            "/api/admin/settings",
            new { activeBranchWindowDays = 0, analysisRetentionDays = 0 },
            Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
        Assert.Equal((0, 0), (firstInsertZero!.ActiveBranchWindowDays, firstInsertZero.AnalysisRetentionDays));
        Assert.Equal(QualityGatePolicy.Default.Conditions, firstInsertZero.QualityGate.Conditions);
        await admin.PatchAsJsonAsync(
            "/api/admin/settings",
            new { activeBranchWindowDays = BranchWindowLimits.DefaultDays, analysisRetentionDays = RetentionLimits.DefaultDays },
            Ct);
    }

    [Fact]
    public async Task Users_make_list_and_revoke_their_tokens()
    {
        await SetMcpAsync(true);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (_, other) = await server.CreateSignedInUserAsync(isAdmin: false);

        var created = await CreateTokenAsync(user, "Claude Code", 30);
        await CreateTokenAsync(other, "Other's", null);
        var list = (await user.GetFromJsonAsync<PersonalTokenEndpoints.PersonalTokensResponse>("/api/auth/tokens", Ct))!;
        var othersDelete = await other.DeleteAsync(new Uri($"/api/auth/tokens/{created.Token.Id}", UriKind.Relative), Ct);
        var delete = await user.DeleteAsync(new Uri($"/api/auth/tokens/{created.Token.Id}", UriKind.Relative), Ct);
        var after = (await user.GetFromJsonAsync<PersonalTokenEndpoints.PersonalTokensResponse>("/api/auth/tokens", Ct))!;

        Assert.StartsWith("lydp_", created.Value, StringComparison.Ordinal);
        Assert.Equal(created.Value[^4..], created.Token.Hint);
        Assert.Equal(30, (created.Token.ExpiresAt!.Value - created.Token.CreatedAt).TotalDays, precision: 3);
        Assert.True(list.McpEnabled);
        Assert.Equal(new Uri("http://localhost/mcp"), list.McpUrl);
        var listed = Assert.Single(list.Tokens);
        Assert.Equal(("Claude Code", created.Token.Id, (DateTimeOffset?)null), (listed.Name, listed.Id, listed.LastUsedAt));
        Assert.DoesNotContain(created.Value, JsonSerializer.Serialize(list), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NoContent), (othersDelete.StatusCode, delete.StatusCode));
        Assert.Empty(after.Tokens);
        await using var db = server.Database.CreateDbContext();
        Assert.DoesNotContain(created.Value, await db.PersonalAccessTokens.Select(t => t.TokenHash).ToListAsync(Ct));
    }

    [Fact]
    public async Task Tokens_are_validated_and_need_mcp_on()
    {
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        await SetMcpAsync(false);

        var whileOff = await user.PostAsJsonAsync("/api/auth/tokens", new { name = "x" }, Ct);
        await SetMcpAsync(true);
        var tooLong = await user.PostAsJsonAsync("/api/auth/tokens", new { name = new string('n', 101) }, Ct);
        var badExpiry = await user.PostAsJsonAsync("/api/auth/tokens", new { name = "x", expiresInDays = 366 }, Ct);
        var defaults = await user.PostAsJsonAsync("/api/auth/tokens", new { }, Ct);
        using var adminKey = server.CreateClient(LydiusTestServer.AdminKey);
        var withAdminKey = await adminKey.GetAsync(new Uri("/api/auth/tokens", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.Conflict, whileOff.StatusCode);
        Assert.Contains("turned off", await whileOff.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.BadRequest, HttpStatusCode.BadRequest), (tooLong.StatusCode, badExpiry.StatusCode));
        var created = (await defaults.Content.ReadFromJsonAsync<PersonalTokenEndpoints.CreatedPersonalTokenResponse>(Ct))!;
        Assert.Equal(("MCP", (DateTimeOffset?)null), (created.Token.Name, created.Token.ExpiresAt));
        Assert.Equal(HttpStatusCode.Unauthorized, withAdminKey.StatusCode);
    }

    [Fact]
    public async Task A_user_has_at_most_twenty_tokens()
    {
        await SetMcpAsync(true);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        for (var i = 0; i < PersonalAccessToken.MaxPerUser; i++)
        {
            await CreateTokenAsync(user, $"t{i}", null);
        }

        var response = await user.PostAsJsonAsync("/api/auth/tokens", new { name = "one more" }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task The_endpoint_is_hidden_while_mcp_is_off()
    {
        await SetMcpAsync(true);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var token = (await CreateTokenAsync(user, "x", null)).Value;
        await SetMcpAsync(false);

        using var client = server.CreateClient(token);
        var response = await InitializeAsync(client);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_endpoint_takes_only_valid_personal_tokens()
    {
        await SetMcpAsync(true);
        var (_, project) = await server.CreateProjectAsync();
        var (userId, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var expired = (await CreateTokenAsync(user, "expired", 1)).Value;
        var revoked = await CreateTokenAsync(user, "revoked", null);
        await user.DeleteAsync(new Uri($"/api/auth/tokens/{revoked.Token.Id}", UriKind.Relative), Ct);
        await using (var db = server.Database.CreateDbContext())
        {
            await db.PersonalAccessTokens.Where(t => t.UserId == userId && t.Name == "expired")
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
        }

        foreach (var bearer in new[] { null, project, LydiusTestServer.AdminKey, expired, revoked.Value, "lydp_nope" })
        {
            using var client = server.CreateClient(bearer);
            var response = await InitializeAsync(client);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // The session cookie is no MCP credential either.
        Assert.Equal(HttpStatusCode.Unauthorized, (await InitializeAsync(user)).StatusCode);
    }

    [Fact]
    public async Task Tools_list_projects_and_read_issues()
    {
        await SetMcpAsync(true);
        var name = $"shop-{Guid.NewGuid():N}";
        var (projectId, projectToken) = await server.CreateProjectAsync(name);
        using (var cli = server.CreateClient(projectToken))
        {
            var upload = await cli.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", "a1a1a1a", [SqlInjection], []), Ct);
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        }

        var (userId, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var token = (await CreateTokenAsync(user, "Claude", null)).Value;
        await using var mcp = await ConnectAsync(token);

        var tools = await mcp.ListToolsAsync(cancellationToken: Ct);
        var projects = await CallAsync<List<ProjectRow>>(mcp, "list_projects", []);
        var issues = await CallAsync<ProjectIssuesResponse>(mcp, "list_issues", new() { ["project"] = name.ToUpperInvariant(), ["severity"] = HighOnly });
        var detail = await CallAsync<ProjectIssueDetail>(mcp, "get_issue", new() { ["project"] = projectId.ToString(), ["id"] = issues.Items[0].Id });
        var unknown = await mcp.CallToolAsync("list_issues", new Dictionary<string, object?> { ["project"] = "no-such-project" }, cancellationToken: Ct);

        Assert.Equal(
            ["dismiss_issue", "get_issue", "list_issues", "list_projects", "reopen_issue"], tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, t => Assert.Equal(t.Name.StartsWith("list_", StringComparison.Ordinal) || t.Name == "get_issue", t.ProtocolTool.Annotations?.ReadOnlyHint));
        var shop = projects.Single(p => p.Name == name);
        Assert.Equal((GateStatus.Passed, 1), (shop.Gate, shop.OpenIssues));
        Assert.Equal(("csharp/sql-injection", 1), (Assert.Single(issues.Items).RuleId, issues.Total));
        Assert.Equal(SqlInjection.Snippet, detail.Snippet);
        Assert.Equal(new Uri($"http://localhost/analyses/{issues.Analysis.Id}/findings/{issues.Items[0].Id}"), detail.Url);
        Assert.True(unknown.IsError);
        Assert.Contains("No project named 'no-such-project'", ((TextContentBlock)unknown.Content[0]).Text, StringComparison.Ordinal);

        await using var db = server.Database.CreateDbContext();
        Assert.NotNull(await db.PersonalAccessTokens.Where(t => t.UserId == userId).Select(t => t.LastUsedAt).SingleAsync(Ct));
    }

    [Fact]
    public async Task Tools_dismiss_and_reopen_issues()
    {
        await SetMcpAsync(true);
        var name = $"shop-{Guid.NewGuid():N}";
        var (_, projectToken) = await server.CreateProjectAsync(name);
        var (_, otherToken) = await server.CreateProjectAsync();
        using (var cli = server.CreateClient(projectToken))
        {
            await cli.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", "a1a1a1a", [SqlInjection], []), Ct);
        }

        long othersIssue;
        using (var cli = server.CreateClient(otherToken))
        {
            await cli.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", "a1a1a1a", [SqlInjection], []), Ct);
            othersIssue = (await cli.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", Ct))!.Items.Single().Id;
        }

        var (userId, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var token = (await CreateTokenAsync(user, "Claude", null)).Value;
        await using var mcp = await ConnectAsync(token);
        var id = (await CallAsync<ProjectIssuesResponse>(mcp, "list_issues", new() { ["project"] = name })).Items.Single().Id;

        var dismissal = await CallAsync<IssueDismissal>(
            mcp, "dismiss_issue", new() { ["project"] = name, ["id"] = id, ["reason"] = "FalsePositive", ["comment"] = "Constant input." });
        var listed = await CallAsync<ProjectIssuesResponse>(mcp, "list_issues", new() { ["project"] = name });
        var detail = await CallAsync<ProjectIssueDetail>(mcp, "get_issue", new() { ["project"] = name, ["id"] = id });
        var wrongProject = await mcp.CallToolAsync(
            "dismiss_issue", new Dictionary<string, object?> { ["project"] = name, ["id"] = othersIssue, ["reason"] = "WontFix" }, cancellationToken: Ct);
        await mcp.CallToolAsync("reopen_issue", new Dictionary<string, object?> { ["project"] = name, ["id"] = id }, cancellationToken: Ct);
        var reopened = await CallAsync<ProjectIssuesResponse>(mcp, "list_issues", new() { ["project"] = name });

        await using var db = server.Database.CreateDbContext();
        var userName = await db.Users.Where(u => u.Id == userId).Select(u => u.UserName).SingleAsync(Ct);
        Assert.Equal((DismissalReason.FalsePositive, "Constant input.", userName), (dismissal.Reason, dismissal.Comment, dismissal.By));
        Assert.Empty(listed.Items);
        Assert.Equal(dismissal, detail.Dismissal);
        Assert.True(wrongProject.IsError);
        Assert.Equal(id, Assert.Single(reopened.Items).Id);
        Assert.Equal(IssueStatus.Open, await db.Issues.Where(i => i.Fingerprint == SqlInjection.Fingerprint)
            .Join(db.Findings.Where(f => f.Id == othersIssue), i => i.LastSeenAnalysisId, f => f.AnalysisId, (i, _) => i.Status).SingleAsync(Ct));
    }

    private async Task<McpClient> ConnectAsync(string token)
    {
        var http = server.CreateClient(token);
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(http.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp },
            http,
            ownsHttpClient: true);
        return await McpClient.CreateAsync(transport, cancellationToken: Ct);
    }

    private static async Task<T> CallAsync<T>(McpClient mcp, string tool, Dictionary<string, object?> arguments)
    {
        var result = await mcp.CallToolAsync(tool, arguments, cancellationToken: Ct);
        var text = ((TextContentBlock)result.Content[0]).Text;
        Assert.True(result.IsError != true, text);
        return JsonSerializer.Deserialize<T>(text, JsonSerializerOptions.Web)!;
    }

    private static async Task<HttpResponseMessage> InitializeAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/mcp", UriKind.Relative))
        {
            Content = new StringContent(
                """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""",
                System.Text.Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return await client.SendAsync(request, Ct);
    }

    private async Task SetMcpAsync(bool enabled)
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = enabled }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<PersonalTokenEndpoints.CreatedPersonalTokenResponse> CreateTokenAsync(HttpClient user, string name, int? days)
    {
        var response = await user.PostAsJsonAsync("/api/auth/tokens", new { name, expiresInDays = days }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PersonalTokenEndpoints.CreatedPersonalTokenResponse>(Ct))!;
    }

    private sealed record Settings(bool McpEnabled, int ActiveBranchWindowDays, int AnalysisRetentionDays, QualityGatePolicy QualityGate);

    private sealed record ProjectRow(Guid Id, string Name, GateStatus? Gate, int? OpenIssues);
}
