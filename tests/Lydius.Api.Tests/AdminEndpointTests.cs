using System.Net;
using System.Net.Http.Json;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

public sealed class AdminEndpointTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    [Theory]
    [InlineData(null)]
    [InlineData("wrong-key")]
    public async Task Creating_projects_requires_the_admin_key(string? key)
    {
        using var client = server.CreateClient(key);

        var response = await client.PostAsJsonAsync("/api/admin/projects", new { name = "x" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_project_token_is_not_an_admin_key()
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync("/api/admin/projects", new { name = "x" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creates_a_project_returning_a_token_that_is_stored_only_as_a_hash()
    {
        using var client = server.CreateClient(LydiusTestServer.AdminKey);
        var name = $"created-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(
            "/api/admin/projects", new { name, repoUrl = "https://github.com/acme/app", mainBranch = "master" }, TestContext.Current.CancellationToken);
        var created = await response.Content.ReadFromJsonAsync<Created>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.StartsWith("lyd_", created!.Token, StringComparison.Ordinal);
        Assert.Equal("master", created.MainBranch);
        await using var db = server.Database.CreateDbContext();
        var stored = await db.Projects.SingleAsync(p => p.Id == created.Id, TestContext.Current.CancellationToken);
        Assert.NotEqual(created.Token, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
    }

    [Fact]
    public async Task Duplicate_names_conflict_and_invalid_input_is_rejected()
    {
        var name = $"dup-{Guid.NewGuid():N}";
        await server.CreateProjectAsync(name);
        using var client = server.CreateClient(LydiusTestServer.AdminKey);

        var duplicate = await client.PostAsJsonAsync("/api/admin/projects", new { name }, TestContext.Current.CancellationToken);
        var blank = await client.PostAsJsonAsync("/api/admin/projects", new { name = " " }, TestContext.Current.CancellationToken);
        var badUrl = await client.PostAsJsonAsync("/api/admin/projects", new { name = "ok", repoUrl = "not a url" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badUrl.StatusCode);
    }

    [Fact]
    public async Task Rotating_the_token_revokes_the_old_one()
    {
        var (id, oldToken) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var rotated = await (await admin.PostAsync(new Uri($"/api/admin/projects/{id}/token", UriKind.Relative), null, TestContext.Current.CancellationToken))
            .Content.ReadFromJsonAsync<Created>(TestContext.Current.CancellationToken);

        Assert.NotEqual(oldToken, rotated!.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, await QueryStatusAsync(oldToken));
        Assert.Equal(HttpStatusCode.OK, await QueryStatusAsync(rotated.Token));
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.PostAsync(new Uri($"/api/admin/projects/{Guid.NewGuid()}/token", UriKind.Relative), null, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Updates_name_and_repository_keeping_fields_left_out()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var name = $"renamed-{Guid.NewGuid():N}";

        var renamed = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { name = $" {name} ", repoUrl = "https://github.com/acme/app" }, ct);
        var settings = await renamed.Content.ReadFromJsonAsync<Settings>(ct);
        var cleared = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "" }, ct)).Content.ReadFromJsonAsync<Settings>(ct);

        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(new Settings(id, name, "https://github.com/acme/app", "main"), settings);
        Assert.Equal(new Settings(id, name, null, "main"), cleared);
    }

    [Fact]
    public async Task Updates_reject_taken_names_invalid_input_and_unknown_projects()
    {
        var ct = TestContext.Current.CancellationToken;
        var taken = $"taken-{Guid.NewGuid():N}";
        await server.CreateProjectAsync(taken);
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { name = taken }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { name = " " }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { mainBranch = "" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { repoUrl = "not a url" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { activeBranchWindowDays = -1 }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { activeBranchWindowDays = BranchWindowLimits.MaximumDays + 1 }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new
        {
            qualityGate = new QualityGatePolicy([new(QualityGateScope.New, Severity.High, QualityGateSeverityMatch.AtOrAbove, -1)]),
        }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PatchAsJsonAsync($"/api/admin/projects/{Guid.NewGuid()}", new { name = "x" }, ct)).StatusCode);
    }

    [Fact]
    public async Task Sets_and_clears_a_projects_active_branch_window()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var set = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { activeBranchWindowDays = 14 }, ct))
            .Content.ReadFromJsonAsync<WindowSettings>(ct);
        var unlimited = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { activeBranchWindowDays = 0 }, ct))
            .Content.ReadFromJsonAsync<WindowSettings>(ct);
        var cleared = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { clearActiveBranchWindowDays = true }, ct))
            .Content.ReadFromJsonAsync<WindowSettings>(ct);

        Assert.Equal(14, set!.ActiveBranchWindowDays);
        Assert.Equal(0, unlimited!.ActiveBranchWindowDays);
        Assert.Null(cleared!.ActiveBranchWindowDays);
    }

    [Fact]
    public async Task Sets_and_clears_a_projects_quality_gate()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        var custom = new QualityGatePolicy(
        [
            new(QualityGateScope.Open, Severity.Critical, QualityGateSeverityMatch.Exact, 0),
            new(QualityGateScope.New, Severity.Medium, QualityGateSeverityMatch.AtOrAbove, 3),
        ]);

        var initialDetail = await user.GetFromJsonAsync<ProjectGateDetail>($"/api/projects/{id}", ct);
        Assert.Null(initialDetail!.QualityGate);
        Assert.Equal(QualityGatePolicy.Default.Conditions, initialDetail.DefaultQualityGate!.Conditions);
        Assert.Equal(QualityGatePolicy.Default.Conditions, initialDetail.EffectiveQualityGate!.Conditions);

        var set = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { qualityGate = custom }, ct))
            .Content.ReadFromJsonAsync<GateSettings>(ct);
        var overrideDetail = await user.GetFromJsonAsync<ProjectGateDetail>($"/api/projects/{id}", ct);
        var cleared = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { clearQualityGate = true }, ct))
            .Content.ReadFromJsonAsync<GateSettings>(ct);
        var clearedDetail = await user.GetFromJsonAsync<ProjectGateDetail>($"/api/projects/{id}", ct);

        Assert.Equal(custom.Conditions, set!.QualityGate!.Conditions);
        Assert.Equal(custom.Conditions, overrideDetail!.QualityGate!.Conditions);
        Assert.Equal(custom.Conditions, overrideDetail.EffectiveQualityGate!.Conditions);
        Assert.Null(cleared!.QualityGate);
        Assert.Null(clearedDetail!.QualityGate);
        Assert.Equal(QualityGatePolicy.Default.Conditions, clearedDetail.EffectiveQualityGate!.Conditions);
        user.Dispose();
    }

    [Fact]
    public async Task Sets_validates_and_clears_branch_retention_rules()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, _) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        BranchRetentionRule[] serverRules = [new("claude/*", 7), new("feature/*", 14), new("qa", 90)];

        var savedServer = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { branchRetentionRules = serverRules }, ct))
            .Content.ReadFromJsonAsync<ServerRetention>(ct);
        var invalidServer = await admin.PatchAsJsonAsync(
            "/api/admin/settings", new { branchRetentionRules = new[] { new BranchRetentionRule("", 7) } }, ct);
        var forbidden = await user.PatchAsJsonAsync("/api/admin/settings", new { branchRetentionRules = serverRules }, ct);
        Assert.Equal(serverRules, savedServer!.BranchRetentionRules);
        Assert.Equal(HttpStatusCode.BadRequest, invalidServer.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var inherited = await user.GetFromJsonAsync<ProjectRetentionDetail>($"/api/projects/{id}", ct);
        Assert.Null(inherited!.BranchRetentionRules);
        Assert.Equal(serverRules, inherited.DefaultBranchRetentionRules);

        var set = await (await admin.PatchAsJsonAsync(
                $"/api/admin/projects/{id}", new { branchRetentionRules = new[] { new BranchRetentionRule(" release/* ", 0), new BranchRetentionRule("*", 30) } }, ct))
            .Content.ReadFromJsonAsync<ProjectRetention>(ct);
        var invalid = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{id}", new { branchRetentionRules = new[] { new BranchRetentionRule("x", 3651) } }, ct);
        var overridden = await user.GetFromJsonAsync<ProjectRetentionDetail>($"/api/projects/{id}", ct);
        var cleared = await (await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { clearBranchRetentionRules = true }, ct))
            .Content.ReadFromJsonAsync<ProjectRetention>(ct);

        Assert.Equal([new BranchRetentionRule("release/*", 0), new BranchRetentionRule("*", 30)], set!.BranchRetentionRules);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(set.BranchRetentionRules, overridden!.BranchRetentionRules);
        Assert.Null(cleared!.BranchRetentionRules);

        await admin.PatchAsJsonAsync("/api/admin/settings", new { branchRetentionRules = Array.Empty<BranchRetentionRule>() }, ct);
        user.Dispose();
    }

    [Fact]
    public async Task Changing_the_main_branch_moves_the_main_flag()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, _) = await server.CreateProjectAsync();
        await using (var db = server.Database.CreateDbContext())
        {
            db.Branches.AddRange(
                new Branch { Id = Guid.NewGuid(), ProjectId = id, Name = "main", IsMain = true },
                new Branch { Id = Guid.NewGuid(), ProjectId = id, Name = "develop" });
            await db.SaveChangesAsync(ct);
        }

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { mainBranch = "develop" }, ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var check = server.Database.CreateDbContext();
        var main = await check.Branches.Where(b => b.ProjectId == id && b.IsMain).Select(b => b.Name).ToListAsync(ct);
        Assert.Equal(["develop"], main);
        Assert.Equal("develop", (await check.Projects.SingleAsync(p => p.Id == id, ct)).MainBranch);
    }

    [Fact]
    public async Task Deleting_a_project_removes_its_branches_and_revokes_its_token()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, token) = await server.CreateProjectAsync();
        await using (var db = server.Database.CreateDbContext())
        {
            db.Branches.Add(new Branch { Id = Guid.NewGuid(), ProjectId = id, Name = "main", IsMain = true });
            await db.SaveChangesAsync(ct);
        }

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var deleted = await admin.DeleteAsync(new Uri($"/api/admin/projects/{id}", UriKind.Relative), ct);
        var again = await admin.DeleteAsync(new Uri($"/api/admin/projects/{id}", UriKind.Relative), ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await QueryStatusAsync(token));
        await using var check = server.Database.CreateDbContext();
        Assert.False(await check.Branches.AnyAsync(b => b.ProjectId == id, ct));
    }

    [Fact]
    public async Task Only_admins_edit_or_delete_projects()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, token) = await server.CreateProjectAsync();
        var (_, member) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var anonymous = server.CreateClient();
        using var project = server.CreateClient(token);

        Assert.Equal(HttpStatusCode.Forbidden, (await member.PatchAsJsonAsync($"/api/admin/projects/{id}", new { name = "x" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.DeleteAsync(new Uri($"/api/admin/projects/{id}", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsync(new Uri($"/api/admin/projects/{id}/token", UriKind.Relative), null, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync(new Uri($"/api/admin/projects/{id}", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await project.DeleteAsync(new Uri($"/api/admin/projects/{id}", UriKind.Relative), ct)).StatusCode);
        member.Dispose();

        await using var db = server.Database.CreateDbContext();
        Assert.True(await db.Projects.AnyAsync(p => p.Id == id, ct));
    }

    [Fact]
    public async Task Admin_endpoints_are_disabled_without_a_configured_key()
    {
        using var noKey = server.WithWebHostBuilder(b => b.UseSetting("Lydius:AdminApiKey", ""));
        using var client = noKey.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "anything");

        var response = await client.PostAsJsonAsync("/api/admin/projects", new { name = "x" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpStatusCode> QueryStatusAsync(string token)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync(
            "/api/advisories/query",
            new AdvisoryQueryRequest([new PackageVersion(Ecosystem.Npm, "lodash", "4.17.21")]),
            TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private sealed record Created(Guid Id, string Name, string MainBranch, string Token);

    private sealed record Settings(Guid Id, string Name, string? RepoUrl, string MainBranch);

    private sealed record WindowSettings(Guid Id, int? ActiveBranchWindowDays);

    private sealed record GateSettings(Guid Id, QualityGatePolicy? QualityGate);

    private sealed record ProjectGateDetail(
        Guid Id,
        QualityGatePolicy? QualityGate,
        QualityGatePolicy? EffectiveQualityGate,
        QualityGatePolicy? DefaultQualityGate);

    private sealed record ServerRetention(IReadOnlyList<BranchRetentionRule> BranchRetentionRules);

    private sealed record ProjectRetention(Guid Id, IReadOnlyList<BranchRetentionRule>? BranchRetentionRules);

    private sealed record ProjectRetentionDetail(
        Guid Id,
        IReadOnlyList<BranchRetentionRule>? BranchRetentionRules,
        IReadOnlyList<BranchRetentionRule>? DefaultBranchRetentionRules);
}
