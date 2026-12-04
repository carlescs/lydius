using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Lydius.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Lydius.Api.Auth;

/// <summary>
/// Two bearer schemes, a server admin key (from configuration, for automation) and per-project CI tokens (for uploads
/// and advisory lookups), plus a session cookie for people signed in to the dashboard (ADR 0012). Admin endpoints take
/// the admin key or a signed-in admin; the dashboard's read endpoints take any signed-in user or the admin key (ADR 0015).
/// A third bearer scheme, personal access tokens, is for the MCP endpoint only (ADR 0031).
/// </summary>
internal static class LydiusAuthentication
{
    public const string AdminScheme = "AdminKey";
    public const string ProjectScheme = "ProjectToken";
    public const string PersonalScheme = "PersonalToken";
    public const string CookieScheme = "Session";
    public const string CookieName = "lydius.session";
    public const string AdminRole = "admin";
    public const string SecurityStampClaim = "lydius:security_stamp";
    public const string AdminPolicy = "Admin";
    public const string ProjectPolicy = "Project";
    public const string UserPolicy = "User";
    public const string ReaderPolicy = "Reader";
    public const string McpPolicy = "Mcp";
    public const string PersonalTokenIdClaim = "lydius:personal_token_id";
    public const string ProjectIdClaim = "lydius:project_id";
    public const string ProjectNameClaim = "lydius:project_name";

    public static IServiceCollection AddLydiusAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.SectionName));

        // Keys in the database: sessions survive restarts and every API replica can read every cookie.
        services.AddDataProtection().SetApplicationName("Lydius").PersistKeysToDbContext<LydiusDbContext>();

        services.AddAuthentication(CookieScheme)
            .AddScheme<AuthenticationSchemeOptions, AdminKeyHandler>(AdminScheme, null)
            .AddScheme<AuthenticationSchemeOptions, ProjectTokenHandler>(ProjectScheme, null)
            .AddScheme<AuthenticationSchemeOptions, PersonalTokenHandler>(PersonalScheme, null)
            .AddCookie(CookieScheme, options =>
            {
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;
                // Strict keeps the cookie off every cross-site request, which is what protects the JSON endpoints from CSRF.
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
                // An API answers with status codes, never with redirects to a login page.
                options.Events.OnRedirectToLogin = context => WriteStatus(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => WriteStatus(context.Response, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.AddAuthenticationSchemes(AdminScheme, CookieScheme).RequireRole(AdminRole))
            .AddPolicy(UserPolicy, policy => policy.AddAuthenticationSchemes(CookieScheme).RequireAuthenticatedUser())
            .AddPolicy(ReaderPolicy, policy => policy.AddAuthenticationSchemes(AdminScheme, CookieScheme).RequireAuthenticatedUser())
            .AddPolicy(ProjectPolicy, policy => policy.AddAuthenticationSchemes(ProjectScheme).RequireAuthenticatedUser())
            .AddPolicy(McpPolicy, policy => policy.AddAuthenticationSchemes(PersonalScheme).RequireAuthenticatedUser());

        return services;
    }

    public static Guid GetProjectId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ProjectIdClaim) ?? throw new InvalidOperationException("Not authenticated with a project token."));

    private static Task WriteStatus(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }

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

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, LydiusAuthentication.AdminRole)], Scheme.Name);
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

/// <summary>
/// Personal access tokens (<c>lydp_…</c>), for the MCP endpoint (ADR 0031): the token's user, if the token has not
/// expired. Last use is recorded at most once an hour, so reads do not write on every call.
/// </summary>
internal sealed class PersonalTokenHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, LydiusDbContext db, TimeProvider time)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = LydiusAuthentication.ReadBearerToken(Request);
        if (token is null)
        {
            return AuthenticateResult.NoResult();
        }

        var hash = PersonalAccessTokens.Hash(token);
        var found = await db.PersonalAccessTokens
            .AsNoTracking()
            .Where(t => t.TokenHash == hash)
            .Select(t => new { t.Id, t.UserId, t.ExpiresAt, t.LastUsedAt, t.User!.UserName, t.User.IsAdmin })
            .SingleOrDefaultAsync(Context.RequestAborted);

        var now = time.GetUtcNow();
        if (found is null || found.ExpiresAt <= now)
        {
            return AuthenticateResult.Fail("Invalid or expired personal access token.");
        }

        if (found.LastUsedAt is not { } lastUsed || now - lastUsed > TimeSpan.FromHours(1))
        {
            await db.PersonalAccessTokens.Where(t => t.Id == found.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.LastUsedAt, now), Context.RequestAborted);
        }

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, found.UserId.ToString()),
            new(ClaimTypes.Name, found.UserName),
            new(LydiusAuthentication.PersonalTokenIdClaim, found.Id.ToString()),
        ];
        if (found.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, LydiusAuthentication.AdminRole));
        }

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name)), Scheme.Name));
    }
}
