using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Oidc;
using Lydius.Api.Users;
using Lydius.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using static Lydius.Api.Oidc.OidcProviderEndpoints;

namespace Lydius.Api.Tests;

public sealed class OidcTests : IClassFixture<LydiusTestServer>, IDisposable
{
    private static readonly string Password = TestPasswords.Make("correct horse battery");

    private readonly LydiusTestServer server;
    private readonly FakeIdentityProvider idp = new();
    private readonly WebApplicationFactory<Program> host;

    public OidcTests(LydiusTestServer server)
    {
        this.server = server;
        host = server.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddHttpClient(OidcClient.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => idp)
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan)));
    }

    [Fact]
    public async Task Admins_set_up_providers_whose_secrets_never_come_back()
    {
        var ct = TestContext.Current.CancellationToken;
        using var admin = Admin();
        var (_, member) = await SignedInAsync();
        var name = $"Corp {Guid.NewGuid():N}";

        var unreachable = await admin.PostAsJsonAsync("/api/admin/oidc-providers", new { name, authority = "https://elsewhere.example.test", clientId = "x" }, ct);
        var plainHttp = await admin.PostAsJsonAsync("/api/admin/oidc-providers", new { name, authority = $"{Uri.UriSchemeHttp}://idp.example.test", clientId = "x" }, ct);
        var created = await admin.PostAsJsonAsync("/api/admin/oidc-providers", new
        {
            name,
            authority = FakeIdentityProvider.Authority + "/",
            clientId = FakeIdentityProvider.ClientId,
            clientSecret = FakeIdentityProvider.ClientSecret,
            scopes = "profile email",
        }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, unreachable.StatusCode);
        Assert.Contains(".well-known/openid-configuration", await unreachable.Content.ReadAsStringAsync(ct));
        Assert.Equal(HttpStatusCode.BadRequest, plainHttp.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.DoesNotContain(FakeIdentityProvider.ClientSecret, await created.Content.ReadAsStringAsync(ct));
        var provider = (await created.Content.ReadFromJsonAsync<OidcProviderSettings>(ct))!;
        Assert.Equal(FakeIdentityProvider.Authority, provider.Authority);
        Assert.Equal("openid profile email", provider.Scopes);
        Assert.True(provider.HasClientSecret);
        Assert.True(provider.Enabled);
        Assert.True(provider.AutoCreateUsers);

        var list = await admin.GetFromJsonAsync<OidcProvidersResponse>("/api/admin/oidc-providers", ct);
        Assert.Equal("https://localhost/api/auth/oidc/callback", list!.RedirectUri);
        Assert.Contains(list.Providers, p => p.Id == provider.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(new Uri("/api/admin/oidc-providers", UriKind.Relative), ct)).StatusCode);

        var disabled = await admin.PatchAsJsonAsync($"/api/admin/oidc-providers/{provider.Id}", new { enabled = false, clientSecret = "" }, ct);
        var updated = (await disabled.Content.ReadFromJsonAsync<OidcProviderSettings>(ct))!;
        Assert.False(updated.Enabled);
        Assert.False(updated.HasClientSecret);
        Assert.Equal(name, updated.Name);
        using var anonymous = Browser();
        var buttons = await anonymous.GetFromJsonAsync<OidcSignIn.ProviderButton[]>("/api/auth/oidc/providers", ct);
        Assert.DoesNotContain(buttons!, b => b.Id == provider.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.PostAsJsonAsync($"/api/auth/oidc/{provider.Id}/sign-in", new { }, ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(new Uri($"/api/admin/oidc-providers/{provider.Id}", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync(new Uri($"/api/admin/oidc-providers/{provider.Id}", UriKind.Relative), ct)).StatusCode);
        member.Dispose();
    }

    [Fact]
    public async Task The_first_sign_in_creates_a_user_without_a_password_and_later_ones_find_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var providerId = await CreateProviderAsync();
        var subject = Guid.NewGuid().ToString();
        var userName = $"jane-{Guid.NewGuid():N}";
        using var browser = Browser();

        var buttons = await browser.GetFromJsonAsync<OidcSignIn.ProviderButton[]>("/api/auth/oidc/providers", ct);
        Assert.Contains(buttons!, b => b.Id == providerId);
        var first = await SignInAsync(browser, providerId, subject, returnUrl: "/projects?page=2", email: $"{userName}@example.test", name: "Jane Doe", preferredUserName: userName);

        Assert.Equal("/projects?page=2", first);
        Assert.Equal("basic", idp.LastClientAuthentication);
        var session = await browser.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct);
        Assert.Equal(userName, session!.User!.UserName);
        Assert.Equal("Jane Doe", session.User.DisplayName);
        Assert.False(session.User.IsAdmin);
        Assert.False(session.User.HasPassword);
        var logins = await browser.GetFromJsonAsync<OidcSignIn.ExternalLoginSummary[]>("/api/auth/external-logins", ct);
        Assert.Equal($"{userName}@example.test", Assert.Single(logins!).Email);

        // The only way in: it cannot be disconnected, and the first password needs no current one.
        Assert.Equal(HttpStatusCode.Conflict, (await browser.DeleteAsync(new Uri($"/api/auth/external-logins/{providerId}", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsJsonAsync("/api/auth/password", new { newPassword = Password }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync(new Uri($"/api/auth/external-logins/{providerId}", UriKind.Relative), ct)).StatusCode);
        Assert.Empty((await browser.GetFromJsonAsync<OidcSignIn.ExternalLoginSummary[]>("/api/auth/external-logins", ct))!);

        // Signed in again with a fresh browser: the same user (by subject, though the name changed at the provider)
        // until it was disconnected above; now the name is taken.
        using var other = Browser();
        Assert.Equal("/sign-in?oidcError=name-taken", await SignInAsync(other, providerId, subject, preferredUserName: userName));
        Assert.Null((await other.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct))!.User);
    }

    [Fact]
    public async Task Users_found_by_subject_whatever_the_provider_now_calls_them()
    {
        var ct = TestContext.Current.CancellationToken;
        var providerId = await CreateProviderAsync();
        var subject = Guid.NewGuid().ToString();
        var userName = $"sam-{Guid.NewGuid():N}";
        using (var first = Browser())
        {
            Assert.Equal("/", await SignInAsync(first, providerId, subject, preferredUserName: userName));
        }

        using var again = Browser();
        Assert.Equal("/", await SignInAsync(again, providerId, subject, preferredUserName: "renamed", email: "new@example.test"));

        Assert.Equal(userName, (await again.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct))!.User!.UserName);
        Assert.Equal("new@example.test", Assert.Single((await again.GetFromJsonAsync<OidcSignIn.ExternalLoginSummary[]>("/api/auth/external-logins", ct))!).Email);
    }

    [Fact]
    public async Task Existing_users_are_never_connected_by_name_only_from_their_account_page()
    {
        var ct = TestContext.Current.CancellationToken;
        var providerId = await CreateProviderAsync();
        var (userName, account) = await SignedInAsync();
        var subject = Guid.NewGuid().ToString();

        // Same name at the provider, not connected: refused, not signed in as the existing user.
        using (var stranger = Browser())
        {
            Assert.Equal("/sign-in?oidcError=name-taken&returnUrl=%2Fprojects", await SignInAsync(stranger, providerId, subject, returnUrl: "/projects", preferredUserName: userName, email: $"{userName}@example.test"));
            Assert.Null((await stranger.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct))!.User);
        }

        var connect = await account.PostAsync(new Uri($"/api/auth/oidc/{providerId}/connect", UriKind.Relative), null, ct);
        var url = (await connect.Content.ReadFromJsonAsync<OidcSignIn.StartResponse>(ct))!.AuthorizationUrl;
        var callback = await account.GetAsync(new Uri(idp.Authorize(url, subject, email: "me@example.test"), UriKind.Relative), ct);

        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal($"/account?oidcConnected={providerId}", callback.Headers.Location!.OriginalString);
        Assert.Equal("me@example.test", Assert.Single((await account.GetFromJsonAsync<OidcSignIn.ExternalLoginSummary[]>("/api/auth/external-logins", ct))!).Email);
        Assert.Equal(HttpStatusCode.Conflict, (await account.PostAsync(new Uri($"/api/auth/oidc/{providerId}/connect", UriKind.Relative), null, ct)).StatusCode);

        using var later = Browser();
        Assert.Equal("/", await SignInAsync(later, providerId, subject));
        Assert.Equal(userName, (await later.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct))!.User!.UserName);

        // A user with a password may disconnect; sign-ins with the provider account then stop finding them.
        Assert.Equal(HttpStatusCode.NoContent, (await account.DeleteAsync(new Uri($"/api/auth/external-logins/{providerId}", UriKind.Relative), ct)).StatusCode);
        using var afterwards = Browser();
        Assert.Equal("/sign-in?oidcError=name-taken", await SignInAsync(afterwards, providerId, subject, preferredUserName: userName));
        account.Dispose();
    }

    [Fact]
    public async Task A_provider_account_connects_to_one_user_only()
    {
        var ct = TestContext.Current.CancellationToken;
        var providerId = await CreateProviderAsync();
        var subject = Guid.NewGuid().ToString();
        using (var owner = Browser())
        {
            await SignInAsync(owner, providerId, subject, preferredUserName: $"owner-{Guid.NewGuid():N}");
        }

        var (_, other) = await SignedInAsync();
        var connect = await other.PostAsync(new Uri($"/api/auth/oidc/{providerId}/connect", UriKind.Relative), null, ct);
        var url = (await connect.Content.ReadFromJsonAsync<OidcSignIn.StartResponse>(ct))!.AuthorizationUrl;
        var callback = await other.GetAsync(new Uri(idp.Authorize(url, subject), UriKind.Relative), ct);

        Assert.Equal("/account?oidcError=connected-to-other", callback.Headers.Location!.OriginalString);
        Assert.Empty((await other.GetFromJsonAsync<OidcSignIn.ExternalLoginSummary[]>("/api/auth/external-logins", ct))!);
        other.Dispose();
    }

    [Fact]
    public async Task Without_automatic_accounts_only_connected_users_sign_in()
    {
        var providerId = await CreateProviderAsync(autoCreateUsers: false);
        using var browser = Browser();

        Assert.Equal("/sign-in?oidcError=not-connected", await SignInAsync(browser, providerId, Guid.NewGuid().ToString(), preferredUserName: $"new-{Guid.NewGuid():N}"));
    }

    [Fact]
    public async Task Callbacks_without_the_flow_cookie_a_matching_nonce_or_consent_are_refused()
    {
        var ct = TestContext.Current.CancellationToken;
        var providerId = await CreateProviderAsync();

        // Another browser (no flow cookie) cannot finish the flow.
        using var browser = Browser();
        var url = await StartAsync(browser, providerId);
        using var attacker = Browser();
        var stolen = await attacker.GetAsync(new Uri(idp.Authorize(url, Guid.NewGuid().ToString(), preferredUserName: $"x-{Guid.NewGuid():N}"), UriKind.Relative), ct);
        Assert.Equal("/sign-in?oidcError=expired", stolen.Headers.Location!.OriginalString);

        // A flow completes once.
        var callback = idp.Authorize(await StartAsync(browser, providerId), Guid.NewGuid().ToString(), preferredUserName: $"y-{Guid.NewGuid():N}");
        Assert.Equal("/", (await browser.GetAsync(new Uri(callback, UriKind.Relative), ct)).Headers.Location!.OriginalString);
        Assert.Equal("/sign-in?oidcError=expired", (await browser.GetAsync(new Uri(callback, UriKind.Relative), ct)).Headers.Location!.OriginalString);

        using var refusing = Browser();
        var refused = FakeIdentityProvider.Refuse(await StartAsync(refusing, providerId), "access_denied");
        Assert.Equal("/sign-in?oidcError=cancelled", (await refusing.GetAsync(new Uri(refused, UriKind.Relative), ct)).Headers.Location!.OriginalString);

        idp.NonceOverride = "replayed";
        using var replay = Browser();
        Assert.Equal("/sign-in?oidcError=failed", await SignInAsync(replay, providerId, Guid.NewGuid().ToString(), preferredUserName: $"z-{Guid.NewGuid():N}"));
        Assert.Null((await replay.GetFromJsonAsync<SessionResponse>("/api/auth/session", ct))!.User);
    }

    [Theory]
    [InlineData("/projects", "/projects")]
    [InlineData("//evil.example", null)]
    [InlineData("/\\evil.example", null)]
    [InlineData("https://evil.example", null)]
    [InlineData("/", null)]
    public void Only_dashboard_paths_are_return_urls(string returnUrl, string? expected) =>
        Assert.Equal(expected, OidcSignIn.SafeReturnUrl(returnUrl));

    [Theory]
    [InlineData("jane.doe", "jane@example.test", "Jane", "jane.doe")]
    [InlineData(null, "jane@example.test", "Jane", "jane@example.test")]
    [InlineData(null, null, "Jane Q. Doe", "Jane.Q..Doe")]
    [InlineData("!!!", null, null, "user-")]
    public void New_user_names_come_from_the_provider_cleaned_up(string? preferred, string? email, string? name, string expected)
    {
        var userName = OidcFlows.UserName(new OidcIdentity("subject-1", email, name, preferred));

        Assert.StartsWith(expected, userName, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        host.Dispose();
        idp.Dispose();
    }

    /// <summary>The flow cookie is always Secure, so browsers here use https.</summary>
    private static readonly WebApplicationFactoryClientOptions Https = new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };

    private HttpClient Admin()
    {
        var client = host.CreateClient(Https);
        client.DefaultRequestHeaders.Authorization = new("Bearer", LydiusTestServer.AdminKey);
        return client;
    }

    private HttpClient Browser() => host.CreateClient(Https);

    private async Task<(string UserName, HttpClient Client)> SignedInAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        var userName = $"user-{Guid.NewGuid():N}";
        await server.CreateUserAsync(userName, Password);
        var client = Browser();
        (await client.PostAsJsonAsync("/api/auth/sign-in", new { userName, password = Password }, ct)).EnsureSuccessStatusCode();
        return (userName, client);
    }

    private async Task<Guid> CreateProviderAsync(bool autoCreateUsers = true)
    {
        using var admin = Admin();
        var response = await admin.PostAsJsonAsync("/api/admin/oidc-providers", new
        {
            name = $"Provider {Guid.NewGuid():N}",
            authority = FakeIdentityProvider.Authority,
            clientId = FakeIdentityProvider.ClientId,
            clientSecret = FakeIdentityProvider.ClientSecret,
            autoCreateUsers,
        }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OidcProviderSettings>(TestContext.Current.CancellationToken))!.Id;
    }

    private static async Task<string> StartAsync(HttpClient browser, Guid providerId, string? returnUrl = null)
    {
        var start = await browser.PostAsJsonAsync($"/api/auth/oidc/{providerId}/sign-in", new { returnUrl }, TestContext.Current.CancellationToken);
        start.EnsureSuccessStatusCode();
        Assert.Contains(start.Headers.GetValues("Set-Cookie"), c => c.StartsWith(OidcSignIn.FlowCookieName + "=", StringComparison.Ordinal)
            && c.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase) && c.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && c.Contains("secure", StringComparison.OrdinalIgnoreCase));
        return (await start.Content.ReadFromJsonAsync<OidcSignIn.StartResponse>(TestContext.Current.CancellationToken))!.AuthorizationUrl;
    }

    /// <summary>The whole round trip; returns where the callback sends the browser.</summary>
    private async Task<string> SignInAsync(
        HttpClient browser, Guid providerId, string subject, string? returnUrl = null, string? email = null, string? name = null, string? preferredUserName = null)
    {
        var url = await StartAsync(browser, providerId, returnUrl);
        var callback = await browser.GetAsync(new Uri(idp.Authorize(url, subject, email, name, preferredUserName), UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        return callback.Headers.Location!.OriginalString;
    }

    private sealed record SessionResponse(CurrentUser? User, bool SetupRequired);
}
