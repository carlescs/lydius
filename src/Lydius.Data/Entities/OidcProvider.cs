namespace Lydius.Data.Entities;

/// <summary>
/// An OpenID Connect identity provider people can sign in with (ADR 0051), set up by an admin in Settings → Sign-in.
/// Lydius is a confidential client of it and uses the authorization code flow with PKCE.
/// </summary>
public sealed class OidcProvider
{
    public const int MaxNameLength = 100;
    public const int MaxAuthorityLength = 500;
    public const int MaxClientIdLength = 200;
    public const int MaxScopesLength = 500;

    public Guid Id { get; set; }

    /// <summary>Shown on the sign-in button ("Sign in with …") and on the account page.</summary>
    public required string Name { get; set; }

    /// <summary>The issuer URL; its <c>/.well-known/openid-configuration</c> describes the provider.</summary>
    public required string Authority { get; set; }

    public required string ClientId { get; set; }

    /// <summary>The client secret, encrypted with Data Protection; null for a public client (PKCE only).</summary>
    public string? ProtectedClientSecret { get; set; }

    /// <summary>Space-separated scopes requested; always includes <c>openid</c>.</summary>
    public required string Scopes { get; set; }

    /// <summary>Disabled providers are not offered and refuse sign-ins, but keep their users' connections.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Creates a Lydius user on the first sign-in of someone the provider knows and no user is connected to. Off, only
    /// users who connected the provider from their account page can sign in with it.
    /// </summary>
    public bool AutoCreateUsers { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
}
