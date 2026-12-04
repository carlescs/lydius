using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Lydius.Api.Tests;

/// <summary>
/// The browser's side of web push: a subscription's keys, and decryption of what the server sends
/// (RFC 8291 from the receiving end, written separately from the server's code).
/// </summary>
internal sealed class FakeBrowser : IDisposable
{
    private readonly ECDiffieHellman key = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);

    public FakeBrowser()
    {
        var q = key.ExportParameters(false).Q;
        PublicKey = [0x04, .. q.X!, .. q.Y!];
    }

    public byte[] PublicKey { get; }

    public byte[] AuthSecret { get; } = RandomNumberGenerator.GetBytes(16);

    public string Endpoint { get; } = $"https://fcm.googleapis.com/fcm/send/{Guid.NewGuid():N}";

    /// <summary>The body of <c>POST /api/auth/push/subscriptions</c>, as <c>PushSubscription.toJSON()</c> gives it.</summary>
    public object Subscription(string? name = null) => new
    {
        endpoint = Endpoint,
        keys = new { p256dh = Base64Url.EncodeToString(PublicKey), auth = Base64Url.EncodeToString(AuthSecret) },
        name,
    };

    public byte[] Decrypt(byte[] body)
    {
        var salt = body[..16];
        var recordSize = BinaryPrimitives.ReadUInt32BigEndian(body.AsSpan(16, 4));
        int idLength = body[20];
        var senderPublic = body.AsSpan(21, idLength).ToArray();
        var ciphertext = body.AsSpan(21 + idLength).ToArray();
        Assert.Equal(65, idLength);
        Assert.True(ciphertext.Length <= recordSize);

        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = senderPublic[1..33], Y = senderPublic[33..] },
        });
        var ecdhSecret = key.DeriveRawSecretAgreement(sender.PublicKey);

        // RFC 8291 section 3.4, spelled out with HMAC as the RFC does.
        var prkKey = HMACSHA256.HashData(AuthSecret, ecdhSecret);
        byte[] keyInfo = [.. "WebPush: info"u8, 0, .. PublicKey, .. senderPublic, 1];
        var ikm = HMACSHA256.HashData(prkKey, keyInfo);
        var prk = HMACSHA256.HashData(salt, ikm);
        byte[] cekInfo = [.. "Content-Encoding: aes128gcm"u8, 0, 1];
        var cek = HMACSHA256.HashData(prk, cekInfo)[..16];
        byte[] nonceInfo = [.. "Content-Encoding: nonce"u8, 0, 1];
        var nonce = HMACSHA256.HashData(prk, nonceInfo)[..12];

        var plaintext = new byte[ciphertext.Length - 16];
        using var aes = new AesGcm(cek, 16);
        aes.Decrypt(nonce, ciphertext[..^16], ciphertext[^16..], plaintext);
        var end = Array.LastIndexOf(plaintext, (byte)0x02);
        Assert.True(end >= 0 && plaintext[(end + 1)..].All(b => b == 0), "The last record ends with 0x02 and zero padding.");
        return plaintext[..end];
    }

    public void Dispose() => key.Dispose();
}

/// <summary>Stands in for the browsers' push services: records what is posted and answers with <see cref="Status"/>.</summary>
internal sealed class FakePushService : HttpMessageHandler
{
    private readonly List<(HttpRequestMessage Request, byte[] Body)> received = [];

    public System.Net.HttpStatusCode Status { get; set; } = System.Net.HttpStatusCode.Created;

    public IReadOnlyList<(HttpRequestMessage Request, byte[] Body)> ReceivedFor(string endpoint)
    {
        lock (received)
        {
            return [.. received.Where(r => r.Request.RequestUri!.AbsoluteUri == endpoint)];
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
        lock (received)
        {
            received.Add((request, body));
        }

        return new HttpResponseMessage(Status);
    }
}
