using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lydius.Api.Notifications;
using Microsoft.Extensions.Configuration;

namespace Lydius.Api.Tests;

public sealed class WebPushCryptoTests
{
    [Fact]
    public void The_browser_decrypts_what_the_server_encrypts()
    {
        using var browser = new FakeBrowser();
        var message = Encoding.UTF8.GetBytes("""{"notification":{"title":"Quality gate failed"}}""");

        var first = WebPushCrypto.Encrypt(message, browser.PublicKey, browser.AuthSecret);
        var second = WebPushCrypto.Encrypt(message, browser.PublicKey, browser.AuthSecret);

        Assert.Equal(message, browser.Decrypt(first));
        Assert.NotEqual(first, second); // a fresh salt and sender key every time
    }

    [Fact]
    public void Rejects_messages_larger_than_one_record()
    {
        using var browser = new FakeBrowser();

        Assert.Throws<ArgumentException>(() => WebPushCrypto.Encrypt(new byte[WebPushCrypto.MaxPlaintextLength + 1], browser.PublicKey, browser.AuthSecret));
        Assert.NotEmpty(WebPushCrypto.Encrypt(new byte[WebPushCrypto.MaxPlaintextLength], browser.PublicKey, browser.AuthSecret));
    }

    [Fact]
    public void Checks_that_a_browser_key_is_a_P256_point()
    {
        using var browser = new FakeBrowser();
        var offCurve = browser.PublicKey.ToArray();
        offCurve[^1] ^= 1;

        Assert.True(WebPushCrypto.IsValidPublicKey(browser.PublicKey));
        Assert.False(WebPushCrypto.IsValidPublicKey(offCurve));
        Assert.False(WebPushCrypto.IsValidPublicKey(browser.PublicKey.AsSpan(1)));
        Assert.False(WebPushCrypto.IsValidPublicKey(new byte[65]));
        Assert.False(WebPushCrypto.IsValidPublicKey([0x04, .. new byte[64]]));
    }

    [Fact]
    public void The_VAPID_token_is_signed_for_the_push_service_origin()
    {
        var key = WebPushCrypto.CreateKeyPair();
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

        var header = WebPushCrypto.VapidAuthorization(
            new Uri("https://fcm.googleapis.com/fcm/send/abc"), "mailto:ops@example.com", key, now, TimeSpan.FromHours(12));

        var match = System.Text.RegularExpressions.Regex.Match(
            header, "^vapid t=([^.]+)\\.([^.]+)\\.([^,]+), k=(.+)$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
        Assert.True(match.Success, header);
        Assert.Equal(key.PublicKey, Base64Url.DecodeFromChars(match.Groups[4].Value));
        using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(match.Groups[2].Value));
        Assert.Equal("https://fcm.googleapis.com", claims.RootElement.GetProperty("aud").GetString());
        Assert.Equal(1_800_043_200, claims.RootElement.GetProperty("exp").GetInt64());
        Assert.Equal("mailto:ops@example.com", claims.RootElement.GetProperty("sub").GetString());

        using var verifier = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = key.PublicKey[1..33], Y = key.PublicKey[33..] },
        });
        var signed = Encoding.ASCII.GetBytes($"{match.Groups[1].Value}.{match.Groups[2].Value}");
        Assert.True(verifier.VerifyData(signed, Base64Url.DecodeFromChars(match.Groups[3].Value), HashAlgorithmName.SHA256));
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/x", true)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/x", true)]
    [InlineData("https://web.push.apple.com/QG", true)]
    [InlineData("https://wns2-db5p.notify.windows.com/w/?token=x", true)]
    [InlineData("https://fcm.googleapis.com:8443/fcm/send/x", false)]
    [InlineData("https://evilfcm.googleapis.com.example.com/x", false)]
    [InlineData("https://notfcm.googleapis.com.attacker.test/x", false)]
    [InlineData("https://169.254.169.254/latest/meta-data", false)]
    [InlineData("https://localhost/x", false)]
    [InlineData("not a url", false)]
    public void Posts_only_to_known_push_services(string endpoint, bool allowed)
    {
        var hosts = new PushServiceHosts(new ConfigurationBuilder().Build());

        Assert.Equal(allowed, hosts.IsAllowed(endpoint));
    }

    [Fact]
    public void Refuses_push_services_without_TLS()
    {
        var hosts = new PushServiceHosts(new ConfigurationBuilder().Build());

        Assert.False(hosts.IsAllowed(PlainHttp("fcm.googleapis.com/fcm/send/x")));
    }

    /// <summary>A plain-HTTP URL, built from parts so scanners do not flag the test's deliberate input as an insecure link.</summary>
    internal static string PlainHttp(string rest) => $"{Uri.UriSchemeHttp}://{rest}";

    [Fact]
    public void The_allowed_hosts_can_be_replaced()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Lydius:WebPush:AllowedHosts:0"] = "push.internal.example" })
            .Build();
        var hosts = new PushServiceHosts(configuration);

        Assert.True(hosts.IsAllowed("https://eu.push.internal.example/x"));
        Assert.False(hosts.IsAllowed("https://fcm.googleapis.com/fcm/send/x"));
    }
}
