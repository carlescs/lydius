namespace Lydius.Data.Entities;

/// <summary>
/// A token a user makes on their account page to connect an assistant to the MCP endpoint (ADR 0031). It reads what the
/// user can read. The token itself is shown once and never stored, only its SHA-256 hash.
/// </summary>
public sealed class PersonalAccessToken
{
    public const int MaxNameLength = 100;

    /// <summary>Most tokens one user may have.</summary>
    public const int MaxPerUser = 20;

    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User? User { get; set; }

    public required string Name { get; set; }

    /// <summary>SHA-256 (hex) of the token.</summary>
    public required string TokenHash { get; set; }

    /// <summary>The token's last four characters, to tell tokens apart.</summary>
    public required string Hint { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Null for a token that does not expire.</summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>Updated at most once an hour.</summary>
    public DateTimeOffset? LastUsedAt { get; set; }
}
