using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.Json;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

public sealed class PasskeyTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    [Fact]
    public async Task Signs_in_with_a_registered_passkey_without_a_user_name()
    {
        var ct = TestContext.Current.CancellationToken;
        var (userId, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();

        var added = await RegisterAsync(owner, authenticator, " Work laptop ");
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var summary = await added.Content.ReadFromJsonAsync<Passkey>(ct);
        Assert.Equal("Work laptop", summary!.Name);
        Assert.Equal(authenticator.Id, summary.Id);
        Assert.Null(summary.LastUsedAt);

        using var browser = server.CreateClient();
        var signedIn = await SignInAsync(browser, authenticator);

        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        var session = await browser.GetFromJsonAsync<Session>("/api/auth/session", ct);
        Assert.Equal(userId, session!.User!.Id);
        var list = await browser.GetFromJsonAsync<Passkey[]>("/api/auth/passkeys", ct);
        Assert.NotNull(Assert.Single(list!).LastUsedAt);
        await using var db = server.Database.CreateDbContext();
        Assert.NotNull((await db.Users.SingleAsync(u => u.Id == userId, ct)).LastSignInAt);
        Assert.Equal(2, (await db.UserPasskeys.SingleAsync(p => p.UserId == userId, ct)).SignCount);
        owner.Dispose();
    }

    [Fact]
    public async Task Each_challenge_works_once_and_only_in_the_browser_that_asked_for_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();
        (await RegisterAsync(owner, authenticator)).EnsureSuccessStatusCode();
        using var browser = server.CreateClient();
        using var otherBrowser = server.CreateClient();

        var options = await (await browser.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null, ct)).Content.ReadAsStringAsync(ct);
        var answer = authenticator.Get(options);
        var elsewhere = await otherBrowser.PostAsJsonAsync("/api/auth/passkey/sign-in", answer, ct);
        var first = await browser.PostAsJsonAsync("/api/auth/passkey/sign-in", answer, ct);
        await browser.PostAsync(new Uri("/api/auth/sign-out", UriKind.Relative), null, ct);
        var replayed = await browser.PostAsJsonAsync("/api/auth/passkey/sign-in", answer, ct);

        Assert.Equal(HttpStatusCode.BadRequest, elsewhere.StatusCode);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, replayed.StatusCode);
        owner.Dispose();
    }

    [Fact]
    public async Task Refuses_unknown_passkeys_other_sites_and_unverified_users()
    {
        var (_, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var registered = new SoftwareAuthenticator();
        (await RegisterAsync(owner, registered)).EnsureSuccessStatusCode();
        using var unknown = new SoftwareAuthenticator();
        using var browser = server.CreateClient();

        var notRegistered = await SignInAsync(browser, unknown);
        registered.Origin = "https://evil.example";
        var phished = await SignInAsync(browser, registered);
        registered.Origin = "http://localhost";
        registered.VerifiesUser = false;
        var unverified = await SignInAsync(browser, registered);

        Assert.Equal(HttpStatusCode.Unauthorized, notRegistered.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, phished.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unverified.StatusCode);
        owner.Dispose();
    }

    [Fact]
    public async Task Only_signed_in_users_add_passkeys_and_each_passkey_once()
    {
        var ct = TestContext.Current.CancellationToken;
        using var anonymous = server.CreateClient();
        var (_, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (_, other) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(new Uri("/api/auth/passkeys/options", UriKind.Relative), null, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/auth/passkeys", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(owner, authenticator)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(other, authenticator)).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<Passkey[]>("/api/auth/passkeys", ct))!);
        owner.Dispose();
        other.Dispose();
    }

    [Fact]
    public async Task Removing_a_passkey_stops_it_and_ends_other_sessions()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (_, stranger) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();
        (await RegisterAsync(owner, authenticator)).EnsureSuccessStatusCode();
        using var otherDevice = server.CreateClient();
        (await SignInAsync(otherDevice, authenticator)).EnsureSuccessStatusCode();

        var notTheirs = await stranger.DeleteAsync(new Uri($"/api/auth/passkeys/{authenticator.Id}", UriKind.Relative), ct);
        var removed = await owner.DeleteAsync(new Uri($"/api/auth/passkeys/{authenticator.Id}", UriKind.Relative), ct);

        Assert.Equal(HttpStatusCode.NotFound, notTheirs.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<Passkey[]>("/api/auth/passkeys", ct))!); // this session continues
        Assert.Null((await otherDevice.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User);
        using var browser = server.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(browser, authenticator)).StatusCode);
        owner.Dispose();
        stranger.Dispose();
    }

    [Fact]
    public async Task Says_which_setting_to_change_when_the_page_is_not_where_passkeys_are_set_up()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var browser = server.CreateClient();
        owner.DefaultRequestHeaders.Add("Origin", "https://lydius.example");
        browser.DefaultRequestHeaders.Add("Origin", "https://lydius.example");

        // Behind a TLS-terminating proxy the API sees http://localhost, not the page's https origin.
        var register = await owner.PostAsync(new Uri("/api/auth/passkeys/options", UriKind.Relative), null, ct);
        var signIn = await browser.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null, ct);

        Assert.Equal(HttpStatusCode.Conflict, register.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, signIn.StatusCode);
        var detail = (await register.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("detail").GetString();
        Assert.Contains("set up for http://localhost", detail, StringComparison.Ordinal);
        Assert.Contains("Lydius:PublicUrl to https://lydius.example", detail, StringComparison.Ordinal);
        owner.Dispose();
    }

    [Fact]
    public async Task Passkeys_follow_the_public_url_behind_a_proxy()
    {
        var ct = TestContext.Current.CancellationToken;
        using var proxied = server.WithWebHostBuilder(b => b.UseSetting("Lydius:PublicUrl", "https://lydius.example/"));
        using var browser = proxied.CreateClient();
        browser.DefaultRequestHeaders.Add("Origin", "https://lydius.example");

        var options = await browser.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null, ct);

        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        Assert.Equal("lydius.example", (await options.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("rpId").GetString());
    }

    internal static async Task<HttpResponseMessage> RegisterAsync(HttpClient client, SoftwareAuthenticator authenticator, string? name = null)
    {
        var options = await client.PostAsync(new Uri("/api/auth/passkeys/options", UriKind.Relative), null);
        options.EnsureSuccessStatusCode();
        var credential = authenticator.Create(await options.Content.ReadAsStringAsync());
        return await client.PostAsJsonAsync("/api/auth/passkeys", new JsonObject { ["name"] = name, ["credential"] = credential });
    }

    internal static async Task<HttpResponseMessage> SignInAsync(HttpClient client, SoftwareAuthenticator authenticator)
    {
        var options = await client.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null);
        options.EnsureSuccessStatusCode();
        return await client.PostAsJsonAsync("/api/auth/passkey/sign-in", authenticator.Get(await options.Content.ReadAsStringAsync()));
    }

    internal sealed record Passkey(string Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, bool IsBackedUp);

    internal sealed record Session(SessionUser? User, bool SetupRequired);

    internal sealed record SessionUser(Guid Id, string UserName);
}
