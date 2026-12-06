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

    /// <summary>Creates a user through the admin API; returns its id.</summary>
    public async Task<Guid> CreateUserAsync(string userName, string password, bool isAdmin = false)
    {
        using var client = CreateClient(AdminKey);
        var response = await client.PostAsJsonAsync("/api/admin/users", new { userName, password, isAdmin });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedUser>())!.Id;
    }

    /// <summary>A client that keeps cookies, signed in as the given user.</summary>
    public async Task<HttpClient> SignInAsync(string userName, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { userName, password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Creates a user (admin or not) with a random name and returns a client signed in as them.</summary>
    public async Task<(Guid Id, HttpClient Client)> CreateSignedInUserAsync(bool isAdmin)
    {
        var userName = $"user-{Guid.NewGuid():N}";
        var password = TestPasswords.Make("correct horse battery");
        var id = await CreateUserAsync(userName, password, isAdmin);
        return (id, await SignInAsync(userName, password));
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
        builder.UseSetting("Lydius:SignInAttemptsPerMinute", "1000");
        builder.UseSetting("PackageMetadata:Enabled", "false");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }

    private sealed record CreatedProject(Guid Id, string Token);

    private sealed record CreatedUser(Guid Id);
}
