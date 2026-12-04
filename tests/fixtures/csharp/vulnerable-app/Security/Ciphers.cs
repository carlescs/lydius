using System.Security.Cryptography;

namespace VulnerableApp.Security;

public static class Ciphers
{
    public static SymmetricAlgorithm Legacy() => DES.Create();

    public static byte[] Encrypt(Aes aes, byte[] data) => aes.EncryptEcb(data, PaddingMode.PKCS7);

    // Safe: authenticated encryption.
    public static AesGcm Modern(byte[] key) => new(key, AesGcm.TagByteSizes.MaxSize);
}
