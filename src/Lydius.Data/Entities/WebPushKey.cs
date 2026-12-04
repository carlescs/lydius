namespace Lydius.Data.Entities;

/// <summary>
/// The server's VAPID key pair, which identifies it to push services (ADR 0028). Generated on first use; at most one
/// row (<see cref="Id"/> is always 1), so every API replica signs with the same key and existing subscriptions keep
/// working across restarts.
/// </summary>
public sealed class WebPushKey
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>P-256 public key as an uncompressed point, base64url; browsers subscribe with it.</summary>
    public required string PublicKey { get; set; }

    /// <summary>P-256 private key (the 32-byte scalar), base64url.</summary>
    public required string PrivateKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
