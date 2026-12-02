namespace VulnerableApp.Legacy;

internal static class Allowed
{
    // lydius:allow csharp/weak-hash: cache key only, not security.
    public static byte[] CacheKey(byte[] data) => System.Security.Cryptography.MD5.HashData(data);
}
