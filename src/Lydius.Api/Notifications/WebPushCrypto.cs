using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lydius.Api.Notifications;

/// <summary>A P-256 key pair in the form web push uses: the public key as an uncompressed point, the private key as its scalar.</summary>
internal sealed record WebPushKeyPair(byte[] PublicKey, byte[] PrivateKey);

/// <summary>
/// The cryptography of web push (ADR 0028), on .NET's own primitives: message encryption for the browser
/// (<see href="https://www.rfc-editor.org/rfc/rfc8291">RFC 8291</see>, <c>aes128gcm</c> from RFC 8188) and the VAPID
/// token that identifies this server to the push service (<see href="https://www.rfc-editor.org/rfc/rfc8292">RFC 8292</see>).
/// </summary>
internal static class WebPushCrypto
{
    /// <summary>The record size written in the header; a message is a single record, so it must fit in it.</summary>
    public const int RecordSize = 4096;

    /// <summary>Largest plaintext that fits one record: the size less the 16-byte tag and the 1-byte padding delimiter.</summary>
    public const int MaxPlaintextLength = RecordSize - 16 - 1;

    private const int PublicKeyLength = 65;

    public static WebPushKeyPair CreateKeyPair()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(includePrivateParameters: true);
        return new WebPushKeyPair(ToUncompressedPoint(parameters.Q), parameters.D!);
    }

    /// <summary>Whether <paramref name="publicKey"/> is a point on P-256 in uncompressed form, as browsers send it.</summary>
    public static bool IsValidPublicKey(ReadOnlySpan<byte> publicKey)
    {
        if (publicKey.Length != PublicKeyLength || publicKey[0] != 0x04)
        {
            return false;
        }

        try
        {
            using var key = ECDiffieHellman.Create(ToParameters(publicKey, null));
            return true;
        }
        catch (Exception ex) when (ex is CryptographicException or PlatformNotSupportedException { InnerException: CryptographicException })
        {
            return false;
        }
    }

    /// <summary>
    /// Encrypts <paramref name="plaintext"/> for one browser subscription: the <c>aes128gcm</c> body, header included.
    /// <paramref name="salt"/> and <paramref name="senderKey"/> are random when not given; tests pass them to repeat a known message.
    /// </summary>
    public static byte[] Encrypt(
        ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> userAgentPublicKey, ReadOnlySpan<byte> authSecret,
        byte[]? salt = null, WebPushKeyPair? senderKey = null)
    {
        if (plaintext.Length > MaxPlaintextLength)
        {
            throw new ArgumentException($"A web push message holds at most {MaxPlaintextLength} bytes.", nameof(plaintext));
        }

        salt ??= RandomNumberGenerator.GetBytes(16);
        senderKey ??= CreateKeyPair();

        using var sender = ECDiffieHellman.Create(ToParameters(senderKey.PublicKey, senderKey.PrivateKey));
        using var receiver = ECDiffieHellman.Create(ToParameters(userAgentPublicKey, null));
        var sharedSecret = sender.DeriveRawSecretAgreement(receiver.PublicKey);

        // IKM = HKDF(auth_secret, ecdh_secret, "WebPush: info" || 0x00 || ua_public || as_public, 32)
        byte[] keyInfo = [.. "WebPush: info\0"u8, .. userAgentPublicKey, .. senderKey.PublicKey];
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, 32, authSecret.ToArray(), keyInfo);
        var contentKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        // One record: the plaintext followed by 0x02, the delimiter of the last record, and no further padding.
        byte[] padded = [.. plaintext, 0x02];
        var body = new byte[16 + 4 + 1 + PublicKeyLength + padded.Length + 16];
        salt.CopyTo(body, 0);
        BinaryPrimitives.WriteUInt32BigEndian(body.AsSpan(16, 4), RecordSize);
        body[20] = PublicKeyLength;
        senderKey.PublicKey.CopyTo(body, 21);
        var header = 21 + PublicKeyLength;

        using var aes = new AesGcm(contentKey, 16);
        aes.Encrypt(nonce, padded, body.AsSpan(header, padded.Length), body.AsSpan(header + padded.Length, 16));
        return body;
    }

    /// <summary>
    /// The <c>Authorization</c> header value for a push service: a VAPID token for the endpoint's origin, valid for
    /// <paramref name="lifetime"/> (push services take at most 24 hours), and the server's public key.
    /// </summary>
    public static string VapidAuthorization(Uri endpoint, string subject, WebPushKeyPair key, DateTimeOffset now, TimeSpan lifetime)
    {
        var audience = endpoint.GetLeftPart(UriPartial.Authority);
        var header = Base64Url.EncodeToString("""{"typ":"JWT","alg":"ES256"}"""u8);
        var claims = Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["aud"] = audience,
            ["exp"] = (now + lifetime).ToUnixTimeSeconds(),
            ["sub"] = subject,
        }));
        var signingInput = $"{header}.{claims}";

        using var signer = ECDsa.Create(ToParameters(key.PublicKey, key.PrivateKey));
        // JWS ES256 wants r || s (IEEE P1363), which is what SignData returns by default.
        var signature = signer.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256);
        return $"vapid t={signingInput}.{Base64Url.EncodeToString(signature)}, k={Base64Url.EncodeToString(key.PublicKey)}";
    }

    private static byte[] ToUncompressedPoint(ECPoint point) => [0x04, .. point.X!, .. point.Y!];

    private static ECParameters ToParameters(ReadOnlySpan<byte> publicKey, byte[]? privateKey)
    {
        if (publicKey.Length != PublicKeyLength || publicKey[0] != 0x04)
        {
            throw new CryptographicException("Expected an uncompressed P-256 point.");
        }

        var parameters = new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = publicKey[1..33].ToArray(), Y = publicKey[33..].ToArray() },
            D = privateKey,
        };
        parameters.Validate();
        return parameters;
    }
}
