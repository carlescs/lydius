namespace Lydius.Data.Entities;

/// <summary>
/// Connects a user to their account at an OpenID Connect provider (ADR 0051): the provider's subject identifier
/// (<c>sub</c>) signs in as this user. One per provider and user; deleted with either.
/// </summary>
public sealed class UserExternalLogin
{
    public const int MaxSubjectLength = 255;
    public const int MaxEmailLength = 320;

    public Guid ProviderId { get; set; }

    public OidcProvider? Provider { get; set; }

    /// <summary>The provider's <c>sub</c> claim, unique and never reassigned within the provider.</summary>
    public required string Subject { get; set; }

    public Guid UserId { get; set; }

    public User? User { get; set; }

    /// <summary>The email (or name) the provider gave at the last sign-in, to tell accounts apart; not used to find users.</summary>
    public string? Email { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }
}
