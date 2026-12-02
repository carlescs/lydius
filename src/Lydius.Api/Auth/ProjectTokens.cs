using System.Security.Cryptography;
using System.Text;

namespace Lydius.Api.Auth;

/// <summary>CI tokens: 256 random bits, shown once, stored only as a SHA-256 hash.</summary>
internal static class ProjectTokens
{
    public const string Prefix = "lyd_";

    public static string Generate() => Prefix + Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>A plain hash is enough: tokens are random and long, so they cannot be guessed from it.</summary>
    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
