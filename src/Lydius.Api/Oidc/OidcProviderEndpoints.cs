using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Oidc;

/// <summary>
/// The OpenID Connect providers admins set up in Settings → Sign-in (ADR 0051), under <c>/api/admin/oidc-providers</c>.
/// Client secrets go in and never come out: answers say only whether one is set.
/// </summary>
internal static class OidcProviderEndpoints
{
    /// <summary>The redirect URI to register with every provider, and the providers.</summary>
    public sealed record OidcProvidersResponse(string RedirectUri, IReadOnlyList<OidcProviderSettings> Providers);

    public sealed record OidcProviderSettings(
        Guid Id,
        string Name,
        string Authority,
        string ClientId,
        bool HasClientSecret,
        string Scopes,
        bool Enabled,
        bool AutoCreateUsers,
        DateTimeOffset CreatedAt,
        int ConnectedUsers);

    /// <summary>
    /// For an update, fields left out (null) keep their value. <c>ClientSecret</c>: null keeps the stored secret, an empty
    /// string removes it (a public client), anything else replaces it.
    /// </summary>
    public sealed record OidcProviderRequest(
        string? Name,
        string? Authority,
        string? ClientId,
        string? ClientSecret,
        string? Scopes,
        bool? Enabled,
        bool? AutoCreateUsers);

    public const string DefaultScopes = "openid profile email";

    private const int MaxClientSecretLength = 1000;

    public static RouteGroupBuilder MapOidcProviderEndpoints(this RouteGroupBuilder admin)
    {
        var providers = admin.MapGroup("/oidc-providers");

        providers.MapGet("/", ListAsync);

        providers.MapPost("/", CreateAsync);

        providers.MapPatch("/{id:guid}", UpdateAsync);

        providers.MapDelete("/{id:guid}", async (Guid id, LydiusDbContext db, CancellationToken ct) =>
            await db.OidcProviders.Where(p => p.Id == id).ExecuteDeleteAsync(ct) == 0 ? Results.NotFound() : Results.NoContent());

        return admin;
    }

    private static async Task<OidcProvidersResponse> ListAsync(HttpContext context, LydiusDbContext db, IConfiguration configuration, CancellationToken ct)
    {
        var providers = await db.OidcProviders.AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new { Provider = p, Connected = db.UserExternalLogins.Count(l => l.ProviderId == p.Id) })
            .ToListAsync(ct);
        return new OidcProvidersResponse(
            OidcSignIn.RedirectUri(context.Request, configuration),
            providers.Select(p => ToSettings(p.Provider, p.Connected)).ToList());
    }

    private static async Task<IResult> CreateAsync(
        OidcProviderRequest request, LydiusDbContext db, OidcClient client, OidcSecrets secrets, TimeProvider time, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var name = Required(request.Name, "name", OidcProvider.MaxNameLength, errors);
        var authority = ValidateAuthority(request.Authority, errors);
        var clientId = Required(request.ClientId, "clientId", OidcProvider.MaxClientIdLength, errors);
        var scopes = ValidateScopes(request.Scopes ?? DefaultScopes, errors);
        ValidateSecret(request.ClientSecret, errors);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (await CheckDiscoveryAsync(client, authority!, ct) is { } unreachable)
        {
            return unreachable;
        }

        var provider = new OidcProvider
        {
            Id = Guid.CreateVersion7(time.GetUtcNow()),
            Name = name!,
            Authority = authority!,
            ClientId = clientId!,
            ProtectedClientSecret = string.IsNullOrEmpty(request.ClientSecret) ? null : secrets.Protect(request.ClientSecret),
            Scopes = scopes!,
            Enabled = request.Enabled ?? true,
            AutoCreateUsers = request.AutoCreateUsers ?? true,
            CreatedAt = time.GetUtcNow(),
        };
        db.OidcProviders.Add(provider);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/admin/oidc-providers/{provider.Id}", ToSettings(provider, 0));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id, OidcProviderRequest request, LydiusDbContext db, OidcClient client, OidcSecrets secrets, CancellationToken ct)
    {
        var (changes, errors) = ValidateUpdate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var provider = await db.OidcProviders.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null)
        {
            return Results.NotFound();
        }

        if (changes.Authority is { } authority && authority != provider.Authority && await CheckDiscoveryAsync(client, authority, ct) is { } unreachable)
        {
            return unreachable;
        }

        Apply(provider, changes, request, secrets);
        await db.SaveChangesAsync(ct);
        var connected = await db.UserExternalLogins.CountAsync(l => l.ProviderId == id, ct);
        return Results.Ok(ToSettings(provider, connected));
    }

    /// <summary>The cleaned-up values of the fields an update gives.</summary>
    private sealed record ProviderChanges(string? Name, string? Authority, string? ClientId, string? Scopes);

    private static (ProviderChanges Changes, Dictionary<string, string[]> Errors) ValidateUpdate(OidcProviderRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var changes = new ProviderChanges(
            request.Name is null ? null : Required(request.Name, "name", OidcProvider.MaxNameLength, errors),
            request.Authority is null ? null : ValidateAuthority(request.Authority, errors),
            request.ClientId is null ? null : Required(request.ClientId, "clientId", OidcProvider.MaxClientIdLength, errors),
            request.Scopes is null ? null : ValidateScopes(request.Scopes, errors));
        ValidateSecret(request.ClientSecret, errors);
        return (changes, errors);
    }

    private static void Apply(OidcProvider provider, ProviderChanges changes, OidcProviderRequest request, OidcSecrets secrets)
    {
        provider.Name = changes.Name ?? provider.Name;
        provider.Authority = changes.Authority ?? provider.Authority;
        provider.ClientId = changes.ClientId ?? provider.ClientId;
        provider.Scopes = changes.Scopes ?? provider.Scopes;
        provider.Enabled = request.Enabled ?? provider.Enabled;
        provider.AutoCreateUsers = request.AutoCreateUsers ?? provider.AutoCreateUsers;
        if (request.ClientSecret is not null)
        {
            provider.ProtectedClientSecret = request.ClientSecret.Length == 0 ? null : secrets.Protect(request.ClientSecret);
        }
    }

    private static OidcProviderSettings ToSettings(OidcProvider provider, int connectedUsers) => new(
        provider.Id,
        provider.Name,
        provider.Authority,
        provider.ClientId,
        provider.ProtectedClientSecret is not null,
        provider.Scopes,
        provider.Enabled,
        provider.AutoCreateUsers,
        provider.CreatedAt,
        connectedUsers);

    /// <summary>Saving a provider Lydius cannot read would only fail later, at someone's sign-in.</summary>
    private static async Task<IResult?> CheckDiscoveryAsync(OidcClient client, string authority, CancellationToken ct)
    {
        try
        {
            var configuration = await client.GetConfigurationAsync(authority, ct);
            return string.IsNullOrEmpty(configuration.AuthorizationEndpoint) || string.IsNullOrEmpty(configuration.TokenEndpoint)
                ? Unreachable(authority, "it lists no authorization or token endpoint")
                : null;
        }
        catch (OidcException ex)
        {
            return Unreachable(authority, ex.InnerException?.GetBaseException().Message ?? ex.Message);
        }
    }

    private static IResult Unreachable(string authority, string reason) => Results.ValidationProblem(new Dictionary<string, string[]>
    {
        ["authority"] = [$"Lydius could not read {OidcClient.DiscoveryUrl(authority)}: {reason}"],
    });

    private static string? Required(string? value, string field, int maxLength, Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength)
        {
            errors[field] = [$"1 to {maxLength} characters are required."];
            return null;
        }

        return trimmed;
    }

    /// <summary>
    /// An absolute https URL without query or fragment; plain http only for a provider on this machine (development).
    /// </summary>
    private static string? ValidateAuthority(string? value, Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > OidcProvider.MaxAuthorityLength
            || !Uri.TryCreate(trimmed, UriKind.Absolute, out var url)
            || !(url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback))
            || url.Query.Length > 0 || url.Fragment.Length > 0 || url.UserInfo.Length > 0)
        {
            errors["authority"] = ["The issuer's https URL is required (http only for localhost), without query or fragment."];
            return null;
        }

        return trimmed;
    }

    private static string? ValidateScopes(string value, Dictionary<string, string[]> errors)
    {
        var scopes = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
        if (!scopes.Contains("openid"))
        {
            scopes.Insert(0, "openid");
        }

        var joined = string.Join(' ', scopes);
        if (joined.Length > OidcProvider.MaxScopesLength || scopes.Any(s => s.Any(c => c is '"' or '\\' || char.IsControl(c))))
        {
            errors["scopes"] = [$"At most {OidcProvider.MaxScopesLength} characters of space-separated scopes."];
            return null;
        }

        return joined;
    }

    private static void ValidateSecret(string? secret, Dictionary<string, string[]> errors)
    {
        if (secret is not null && secret.Length > MaxClientSecretLength)
        {
            errors["clientSecret"] = [$"At most {MaxClientSecretLength} characters."];
        }
    }
}

/// <summary>Encrypts client secrets at rest with Data Protection, whose keys are in the database too (ADR 0012).</summary>
internal sealed class OidcSecrets(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector protector = dataProtection.CreateProtector("Lydius.Oidc.ClientSecret");

    public string Protect(string secret) => protector.Protect(secret);

    public string? Unprotect(string? protectedSecret) => protectedSecret is null ? null : protector.Unprotect(protectedSecret);
}
