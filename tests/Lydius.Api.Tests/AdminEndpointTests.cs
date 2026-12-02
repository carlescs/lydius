using System.Net;
using System.Net.Http.Json;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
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
}
