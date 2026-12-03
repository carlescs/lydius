namespace Lydius.Data.Entities;

/// <summary>A person who signs in to the dashboard. The first one is created by the setup assistant.</summary>
public sealed class User
{
    public Guid Id { get; set; }

    /// <summary>Sign-in name as entered; unique ignoring case (see <see cref="NormalizedUserName"/>).</summary>
    public required string UserName { get; set; }

    /// <summary>Lower-case <see cref="UserName"/>, for case-insensitive uniqueness and lookups.</summary>
    public required string NormalizedUserName { get; set; }

    public string? DisplayName { get; set; }

    /// <summary>PBKDF2 hash in ASP.NET Core Identity's format; never the password itself.</summary>
    public required string PasswordHash { get; set; }

    /// <summary>Changes when the password changes, so sessions signed in with the old one stop working.</summary>
    public required string SecurityStamp { get; set; }

    public bool IsAdmin { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastSignInAt { get; set; }
}
