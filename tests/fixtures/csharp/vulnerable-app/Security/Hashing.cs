using System.Security.Cryptography;

namespace VulnerableApp.Security;

public static class Hashing
{
    public static byte[] Fingerprint(byte[] data) => MD5.HashData(data);

    public static byte[] Legacy(byte[] data)
    {
        using var sha1 = SHA1.Create();
        return sha1.ComputeHash(data);
    }

    // Safe.
    public static byte[] Modern(byte[] data) => SHA256.HashData(data);
}
