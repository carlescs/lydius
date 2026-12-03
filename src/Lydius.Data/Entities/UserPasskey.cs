namespace Lydius.Data.Entities;

/// <summary>
/// A WebAuthn credential (passkey) a user registered to sign in without a password (ADR 0017). Only the public key is
/// stored; the private key never leaves the user's authenticator.
/// </summary>
public sealed class UserPasskey
{
    /// <summary>The credential id the authenticator chose; unique across all users.</summary>
    public required byte[] CredentialId { get; set; }

    public Guid UserId { get; set; }

    public User? User { get; set; }

    /// <summary>A name the user chose, such as "Work laptop".</summary>
    public required string Name { get; set; }

    /// <summary>COSE-encoded public key.</summary>
    public required byte[] PublicKey { get; set; }

    /// <summary>Authenticator signature counter; most passkeys leave it at 0.</summary>
    public long SignCount { get; set; }

    /// <summary>How the browser can reach the authenticator (<c>internal</c>, <c>usb</c>, <c>hybrid</c>...).</summary>
    public string[] Transports { get; set; } = [];

    public bool IsUserVerified { get; set; }

    /// <summary>The passkey may be synced to other devices (for example by a password manager).</summary>
    public bool IsBackupEligible { get; set; }

    public bool IsBackedUp { get; set; }

    /// <summary>The attestation object and client data from registration, kept for later audits.</summary>
    public required byte[] AttestationObject { get; set; }

    public required byte[] ClientDataJson { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }
}
