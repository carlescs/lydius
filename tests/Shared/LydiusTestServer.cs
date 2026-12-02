using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lydius.Testing;

/// <summary>
/// The API in memory on a throwaway PostgreSQL database seeded with the OSV fixtures
/// (GHSA-xvch-5gv4-984h, minimist, is withdrawn so tests can check that it never matches).
/// </summary>
public sealed class LydiusTestServer : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminKey = "test-admin-key";

    public PostgresDatabase Database { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await Database.InitializeAsync();
        await using var db = Database.CreateDbContext();
        await AdvisorySeed.SeedFixturesAsync(db, withdrawnIds: "GHSA-xvch-5gv4-984h");
    }

    /// <summary>Creates a project through the admin API and returns its id and CI token.</summary>
    public async Task<(Guid Id, string Token)> CreateProjectAsync(string? name = null, string mainBranch = "main")
    {
        using var client = CreateClient(AdminKey);
        var response = await client.PostAsJsonAsync(
            "/api/admin/projects", new { name = name ?? $"project-{Guid.NewGuid():N}", mainBranch });
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<CreatedProject>();
        return (created!.Id, created.Token);
    }

    public HttpClient CreateClient(string? bearerToken)
    {
        var client = CreateClient();
        if (bearerToken is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Lydius", Database.ConnectionString);
        builder.UseSetting("Lydius:AdminApiKey", AdminKey);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }

    private sealed record CreatedProject(Guid Id, string Token);
}
