using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Lydius.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Lydius.Api.Auth;

/// <summary>
/// Two bearer schemes: a server admin key (from configuration, for managing projects) and per-project
/// CI tokens (for uploads and advisory lookups). Read-only dashboard endpoints are not protected yet.
/// </summary>
internal static class LydiusAuthentication
{
    public const string AdminScheme = "AdminKey";
    public const string ProjectScheme = "ProjectToken";
    public const string AdminPolicy = "Admin";
    public const string ProjectPolicy = "Project";
    public const string ProjectIdClaim = "lydius:project_id";
    public const string ProjectNameClaim = "lydius:project_name";

    public static IServiceCollection AddLydiusAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.SectionName));

        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, AdminKeyHandler>(AdminScheme, null)
            .AddScheme<AuthenticationSchemeOptions, ProjectTokenHandler>(ProjectScheme, null);

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.AddAuthenticationSchemes(AdminScheme).RequireAuthenticatedUser())
            .AddPolicy(ProjectPolicy, policy => policy.AddAuthenticationSchemes(ProjectScheme).RequireAuthenticatedUser());

        return services;
    }

    public static Guid GetProjectId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ProjectIdClaim) ?? throw new InvalidOperationException("Not authenticated with a project token."));

    internal static string? ReadBearerToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) && header.Length > 7
            ? header[7..].Trim()
            : null;
    }
}

public sealed class AdminOptions
{
    public const string SectionName = "Lydius";

    /// <summary>Bearer key for <c>/api/admin</c>. Admin endpoints are disabled while it is empty.</summary>
    public string? AdminApiKey { get; set; }
}

internal sealed class AdminKeyHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IOptionsMonitor<AdminOptions> admin)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var presented = LydiusAuthentication.ReadBearerToken(Request);
        if (presented is null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var configured = admin.CurrentValue.AdminApiKey;
        if (string.IsNullOrWhiteSpace(configured))
        {
            return Task.FromResult(AuthenticateResult.Fail("No admin API key is configured on this server."));
        }

        // Compare hashes so the comparison is constant-time regardless of key lengths.
        var match = CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(presented)), SHA256.HashData(Encoding.UTF8.GetBytes(configured)));
        if (!match)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid admin API key."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, "admin")], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

internal sealed class ProjectTokenHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, LydiusDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = LydiusAuthentication.ReadBearerToken(Request);
        if (token is null)
        {
            return AuthenticateResult.NoResult();
        }

        var hash = ProjectTokens.Hash(token);
        var project = await db.Projects
            .AsNoTracking()
            .Where(p => p.TokenHash == hash)
            .Select(p => new { p.Id, p.Name })
            .SingleOrDefaultAsync(Context.RequestAborted);

        if (project is null)
        {
            return AuthenticateResult.Fail("Invalid project token.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(LydiusAuthentication.ProjectIdClaim, project.Id.ToString()),
                new Claim(LydiusAuthentication.ProjectNameClaim, project.Name),
            ],
            Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}
