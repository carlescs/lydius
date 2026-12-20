using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lydius.Api.Notifications;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Lydius.Api.Tests;

public sealed class PushNotificationTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static readonly UploadedFinding Critical = new(
        "A", FindingKind.Sca, Severity.Critical, "Problem A", "package-lock.json", Line: null,
        Fingerprint.Compute("A", "package-lock.json", "npm:pkg", null).Value, HelpUri: null);

    [Fact]
    public async Task Hands_out_one_public_key_to_signed_in_users()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, client) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var anonymous = server.CreateClient();

        var first = await client.GetFromJsonAsync<NotificationEndpoints.PublicKeyResponse>("/api/auth/push/key", ct);
        var second = await client.GetFromJsonAsync<NotificationEndpoints.PublicKeyResponse>("/api/auth/push/key", ct);

        Assert.Equal(first, second);
        Assert.True(WebPushCrypto.IsValidPublicKey(System.Buffers.Text.Base64Url.DecodeFromChars(first!.PublicKey)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/auth/push/key", UriKind.Relative), ct)).StatusCode);
        client.Dispose();
    }

    [Fact]
    public async Task Registers_lists_and_removes_a_users_devices()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, client) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (_, other) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var browser = new FakeBrowser();

        var created = await client.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription("Chrome on Android"), ct);
        var again = await client.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription("Chrome on Android"), ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var device = Assert.Single((await client.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);
        Assert.Equal(("Chrome on Android", browser.Endpoint), (device.Name, device.Endpoint));
        Assert.Empty((await other.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);

        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(new Uri($"/api/auth/push/subscriptions/{device.Id}", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(new Uri($"/api/auth/push/subscriptions/{device.Id}", UriKind.Relative), ct)).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);
        client.Dispose();
        other.Dispose();
    }

    [Fact]
    public async Task A_browser_belongs_to_the_user_who_registered_it_last()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, first) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (_, second) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var browser = new FakeBrowser();

        await first.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription(), ct);
        await second.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription(), ct);

        Assert.Empty((await first.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);
        Assert.Single((await second.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);
        first.Dispose();
        second.Dispose();
    }

    [Fact]
    public async Task Refuses_unknown_push_services_and_bad_keys()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, client) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var browser = new FakeBrowser();
        var keys = new { p256dh = System.Buffers.Text.Base64Url.EncodeToString(browser.PublicKey), auth = System.Buffers.Text.Base64Url.EncodeToString(browser.AuthSecret) };

        var internalHost = await client.PostAsJsonAsync("/api/auth/push/subscriptions", new { endpoint = "https://10.0.0.1/admin", keys }, ct);
        var plainHttp = await client.PostAsJsonAsync("/api/auth/push/subscriptions", new { endpoint = WebPushCryptoTests.PlainHttp("fcm.googleapis.com/fcm/send/x"), keys }, ct);
        var badKey = await client.PostAsJsonAsync("/api/auth/push/subscriptions", new { endpoint = browser.Endpoint, keys = new { p256dh = "AAAA", keys.auth } }, ct);
        var badAuth = await client.PostAsJsonAsync("/api/auth/push/subscriptions", new { endpoint = browser.Endpoint, keys = new { keys.p256dh, auth = "AAAA" } }, ct);
        using var anonymous = server.CreateClient();
        var signedOut = await anonymous.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription(), ct);

        Assert.Equal(HttpStatusCode.BadRequest, internalHost.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, plainHttp.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badKey.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badAuth.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        client.Dispose();
    }

    [Fact]
    public async Task Notifies_when_the_gate_fails_on_main_and_only_users_who_want_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var push = new FakePushService();
        using var host = WithPushService(push);
        var (_, wants) = await SignedInAsync(host);
        var (_, optedOut) = await SignedInAsync(host);
        using var wantsBrowser = new FakeBrowser();
        using var optedOutBrowser = new FakeBrowser();
        await wants.PostAsJsonAsync("/api/auth/push/subscriptions", wantsBrowser.Subscription(), ct);
        await optedOut.PostAsJsonAsync("/api/auth/push/subscriptions", optedOutBrowser.Subscription(), ct);
        var off = await optedOut.PutAsJsonAsync("/api/auth/preferences", new { notifications = new { mainGateFailed = false } }, ct);
        Assert.False((await off.Content.ReadFromJsonAsync<Users.CurrentUser>(ct))!.Notifications.MainGateFailed);

        var (_, token) = await server.CreateProjectAsync("push-" + Guid.NewGuid().ToString("N")[..8]);
        await UploadAsync(host, token, new AnalysisUploadRequest("main", "aaaaaaa1", [], []));
        await UploadAsync(host, token, new AnalysisUploadRequest("feature/x", "bbbbbbb2", [Critical], [])); // not main: quiet
        var failed = await UploadAsync(host, token, new AnalysisUploadRequest("main", "ccccccc3", [Critical], []));

        Assert.Equal(GateStatus.Failed, failed.Gate);
        var (request, body) = Assert.Single(await WaitForAsync(push, wantsBrowser.Endpoint, 1));
        using var payload = JsonDocument.Parse(wantsBrowser.Decrypt(body));
        var notification = payload.RootElement.GetProperty("notification");
        Assert.Equal($"Quality gate failed · {failed.Project}", notification.GetProperty("title").GetString());
        Assert.Equal("main at ccccccc: 1 new critical or high issue.", notification.GetProperty("body").GetString());
        Assert.Equal($"/analyses/{failed.AnalysisId}", notification.GetProperty("data").GetProperty("onActionClick").GetProperty("default").GetProperty("url").GetString());
        Assert.StartsWith("vapid t=", request.Headers.Authorization!.ToString(), StringComparison.Ordinal);
        Assert.Equal("aes128gcm", Assert.Single(request.Content!.Headers.ContentEncoding));
        Assert.True(request.Headers.Contains("TTL"));
        Assert.Empty(push.ReceivedFor(optedOutBrowser.Endpoint));
        wants.Dispose();
        optedOut.Dispose();
    }

    [Fact]
    public async Task Merge_request_failures_notify_only_users_who_turned_them_on()
    {
        var ct = TestContext.Current.CancellationToken;
        var push = new FakePushService();
        using var host = WithPushService(push);
        var (_, client) = await SignedInAsync(host);
        var (_, mainOnly) = await SignedInAsync(host);
        using var browser = new FakeBrowser();
        using var mainOnlyBrowser = new FakeBrowser();
        await client.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription(), ct);
        await mainOnly.PostAsJsonAsync("/api/auth/push/subscriptions", mainOnlyBrowser.Subscription(), ct);
        await client.PutAsJsonAsync("/api/auth/preferences", new { notifications = new { mergeRequestGateFailed = true } }, ct);
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(host, token, new AnalysisUploadRequest("main", "aaaaaaa1", [], []));

        await UploadAsync(host, token, new AnalysisUploadRequest("feature/x", "ccccccc3", [Critical], []) { MergeRequest = new("7", "main") });

        var (_, body) = Assert.Single(await WaitForAsync(push, browser.Endpoint, 1));
        using var payload = JsonDocument.Parse(browser.Decrypt(body));
        Assert.StartsWith("Merge request 7 (feature/x → main) at ccccccc", payload.RootElement.GetProperty("notification").GetProperty("body").GetString(), StringComparison.Ordinal);
        Assert.Empty(push.ReceivedFor(mainOnlyBrowser.Endpoint));
        client.Dispose();
        mainOnly.Dispose();
    }

    [Fact]
    public async Task Test_notifications_reach_every_device_and_forget_expired_ones()
    {
        var ct = TestContext.Current.CancellationToken;
        var push = new FakePushService();
        using var host = WithPushService(push);
        var (_, client) = await SignedInAsync(host);
        using var phone = new FakeBrowser();
        using var laptop = new FakeBrowser();
        await client.PostAsJsonAsync("/api/auth/push/subscriptions", phone.Subscription("Phone"), ct);
        await client.PostAsJsonAsync("/api/auth/push/subscriptions", laptop.Subscription("Laptop"), ct);

        var sent = await (await client.PostAsync(new Uri("/api/auth/push/test", UriKind.Relative), null, ct)).Content.ReadFromJsonAsync<NotificationEndpoints.TestResponse>(ct);
        push.Status = HttpStatusCode.Gone;
        var expired = await (await client.PostAsync(new Uri("/api/auth/push/test", UriKind.Relative), null, ct)).Content.ReadFromJsonAsync<NotificationEndpoints.TestResponse>(ct);

        Assert.Equal(new NotificationEndpoints.TestResponse(2, 2), sent);
        Assert.Equal(new NotificationEndpoints.TestResponse(2, 0), expired);
        using var payload = JsonDocument.Parse(phone.Decrypt(push.ReceivedFor(phone.Endpoint)[0].Body));
        Assert.Equal("Lydius notifications work", payload.RootElement.GetProperty("notification").GetProperty("title").GetString());
        Assert.Empty((await client.GetFromJsonAsync<NotificationEndpoints.SubscriptionSummary[]>("/api/auth/push/subscriptions", ct))!);
        client.Dispose();
    }

    [Fact]
    public async Task Notifies_when_advisory_sync_finds_new_vulnerability_on_main()
    {
        var ct = TestContext.Current.CancellationToken;
        var push = new FakePushService();
        using var host = WithPushService(push);
        var (_, client) = await SignedInAsync(host);
        using var browser = new FakeBrowser();
        await client.PostAsJsonAsync("/api/auth/push/subscriptions", browser.Subscription("Browser"), ct);

        var (projectId, token) = await server.CreateProjectAsync($"advisory-push-{Guid.NewGuid():N}");
        await UploadAsync(host, token, new AnalysisUploadRequest("main", "aaaaaaa1", [], []));
        var second = await UploadAsync(host, token, new AnalysisUploadRequest("main", "bbbbbbb2", [Critical with { RuleId = "GHSA-xvch-5gv4-984h" }], []));

        // Wait for the gate-failed notification from the upload itself, then exercise the advisory-sync notification path.
        await WaitForAsync(push, browser.Endpoint, 1);

        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<PushNotifier>()
                .NotifyAdvisoryMatchAsync(second.AnalysisId, dashboardUrl: null, ct);
        }

        var received = await WaitForAsync(push, browser.Endpoint, 2);
        Assert.Equal(2, received.Count);
        var message = received[1];
        using var payload = JsonDocument.Parse(browser.Decrypt(message.Body));
        var notification = payload.RootElement.GetProperty("notification");
        Assert.StartsWith("New vulnerability · ", notification.GetProperty("title").GetString(), StringComparison.Ordinal);
        Assert.Contains("GHSA-xvch-5gv4-984h", notification.GetProperty("body").GetString(), StringComparison.Ordinal);
        Assert.Equal(
            $"/projects/{projectId}/analyses/{second.AnalysisId}",
            notification.GetProperty("data").GetProperty("onActionClick").GetProperty("default").GetProperty("url").GetString());
        client.Dispose();
    }

    private WebApplicationFactory<Program> WithPushService(FakePushService push) =>
        server.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddHttpClient(WebPushSender.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => push)));

    private static async Task<(string UserName, HttpClient Client)> SignedInAsync(WebApplicationFactory<Program> host)
    {
        var ct = TestContext.Current.CancellationToken;
        var userName = $"user-{Guid.NewGuid():N}";
        var password = TestPasswords.Make("correct horse battery");
        using (var admin = host.CreateClient())
        {
            admin.DefaultRequestHeaders.Authorization = new("Bearer", LydiusTestServer.AdminKey);
            (await admin.PostAsJsonAsync("/api/admin/users", new { userName, password }, ct)).EnsureSuccessStatusCode();
        }

        var client = host.CreateClient();
        (await client.PostAsJsonAsync("/api/auth/sign-in", new { userName, password }, ct)).EnsureSuccessStatusCode();
        return (userName, client);
    }

    private static async Task<AnalysisUploadResponse> UploadAsync(WebApplicationFactory<Program> host, string token, AnalysisUploadRequest upload)
    {
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        var response = await client.PostAsJsonAsync("/api/analyses", upload, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(TestContext.Current.CancellationToken))!;
    }

    /// <summary>Notifications go out in the background: waits until <paramref name="count"/> arrived, then a little longer for extras.</summary>
    private static async Task<IReadOnlyList<(HttpRequestMessage Request, byte[] Body)>> WaitForAsync(FakePushService push, string endpoint, int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (push.ReceivedFor(endpoint).Count < count && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        await Task.Delay(300, TestContext.Current.CancellationToken);
        return push.ReceivedFor(endpoint);
    }
}
