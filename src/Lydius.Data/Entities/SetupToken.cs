namespace Lydius.Data.Entities;

/// <summary>
/// The one-time token the setup assistant asks for (ADR 0013). At most one row (<see cref="Id"/> is always 1), so every
/// API replica logs and accepts the same token. Deleted when the first admin is created.
/// </summary>
public sealed class SetupToken
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public required string Token { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
