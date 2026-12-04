using System.Security.Cryptography;

namespace Lydius.Api.Auth;

/// <summary>Personal access tokens: 256 random bits, shown once, stored only as a SHA-256 hash (ADR 0031).</summary>
internal static class PersonalAccessTokens
{
    /// <summary>Unlike project tokens (<c>lyd_</c>), so a token pasted in the wrong place is easy to recognize.</summary>
    public const string Prefix = "lydp_";

    public static string Generate() =>
        Prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string token) => ProjectTokens.Hash(token);

    public static string Hint(string token) => token[^4..];
}
