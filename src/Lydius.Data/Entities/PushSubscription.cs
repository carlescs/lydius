namespace Lydius.Data.Entities;

/// <summary>
/// A browser on one of a user's devices that receives web push notifications (ADR 0028). The browser's push service
/// gives the endpoint and keys when the user turns notifications on; the server encrypts each message for them.
/// </summary>
public sealed class PushSubscription
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User? User { get; set; }

    /// <summary>The push service URL messages are posted to; unique, it identifies the browser.</summary>
    public required string Endpoint { get; set; }

    /// <summary>The browser's P-256 public key (base64url, uncompressed point).</summary>
    public required string P256dh { get; set; }

    /// <summary>The browser's 16-byte authentication secret (base64url).</summary>
    public required string Auth { get; set; }

    /// <summary>A name for the device, such as "Chrome on Android".</summary>
    public required string Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When the push service last accepted a message for it.</summary>
    public DateTimeOffset? LastSentAt { get; set; }
}
