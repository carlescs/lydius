using System.Security.Cryptography;

namespace VulnerableApp.Security;

public static class Tokens
{
    public static string NewResetCode() => Random.Shared.Next(100_000, 1_000_000).ToString();

    // Safe: a cryptographic generator, and Random for jitter.
    public static string NewSessionId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static TimeSpan RetryDelay() => TimeSpan.FromMilliseconds(Random.Shared.Next(100, 500));
}
