using System.Net;
using System.Net.Http.Json;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using static Lydius.Api.Tests.PasskeyTests;

namespace Lydius.Api.Tests;

/// <summary>
/// The server-wide passkey switch (ADR 0054). Its own fixture: turning passkeys off would break <see cref="PasskeyTests"/>
/// running against the same server.
/// </summary>
public sealed class PasskeySettingTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Passkeys_are_on_by_default_and_only_admins_turn_them_off()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var anonymous = server.CreateClient();
        await using (var db = server.Database.CreateDbContext())
        {
            await db.ServerSettings.ExecuteDeleteAsync(Ct); // no row: the defaults
        }

        try
        {
            var initial = await admin.GetFromJsonAsync<Settings>("/api/admin/settings", Ct);
            var initialStatus = await anonymous.GetFromJsonAsync<Status>("/api/auth/passkey/status", Ct);
            var forbidden = await user.PatchAsJsonAsync("/api/admin/settings", new { passkeysEnabled = false }, Ct);
            var off = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { passkeysEnabled = false }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
            var unchanged = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { mcpEnabled = false }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);
            var offStatus = await anonymous.GetFromJsonAsync<Status>("/api/auth/passkey/status", Ct);
            var on = await (await admin.PatchAsJsonAsync("/api/admin/settings", new { passkeysEnabled = true }, Ct)).Content.ReadFromJsonAsync<Settings>(Ct);

            Assert.True(initial!.PasskeysEnabled);
            Assert.True(initialStatus!.Enabled);
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            Assert.False(off!.PasskeysEnabled);
            Assert.False(unchanged!.PasskeysEnabled);
            Assert.False(offStatus!.Enabled);
            Assert.True(on!.PasskeysEnabled);
        }
        finally
        {
            await SetPasskeysAsync(admin, enabled: true);
            user.Dispose();
        }
    }

    [Fact]
    public async Task While_passkeys_are_off_nobody_signs_in_with_one_or_adds_one()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (userId, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();
        (await RegisterAsync(owner, authenticator)).EnsureSuccessStatusCode();
        using var browser = server.CreateClient();
        var pending = await (await browser.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null, Ct)).Content.ReadAsStringAsync(Ct);

        try
        {
            await SetPasskeysAsync(admin, enabled: false);

            // A challenge from before the switch does not work either.
            var signIn = await browser.PostAsJsonAsync("/api/auth/passkey/sign-in", authenticator.Get(pending), Ct);
            var signInOptions = await browser.PostAsync(new Uri("/api/auth/passkey/options", UriKind.Relative), null, Ct);
            var registrationOptions = await owner.PostAsync(new Uri("/api/auth/passkeys/options", UriKind.Relative), null, Ct);
            var add = await owner.PostAsJsonAsync("/api/auth/passkeys", new { name = "Another", credential = new { } }, Ct);
            var list = await owner.GetFromJsonAsync<Passkey[]>("/api/auth/passkeys", Ct);

            Assert.Equal(HttpStatusCode.Forbidden, signIn.StatusCode);
            Assert.Null((await browser.GetFromJsonAsync<Session>("/api/auth/session", Ct))!.User);
            Assert.Equal(HttpStatusCode.Forbidden, signInOptions.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, registrationOptions.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
            Assert.Single(list!); // still listed, so people can remove them

            await SetPasskeysAsync(admin, enabled: true);
            var again = await SignInAsync(browser, authenticator);

            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            Assert.Equal(userId, (await browser.GetFromJsonAsync<Session>("/api/auth/session", Ct))!.User!.Id);
        }
        finally
        {
            await SetPasskeysAsync(admin, enabled: true);
            owner.Dispose();
        }
    }

    [Fact]
    public async Task While_passkeys_are_off_they_do_not_count_as_a_way_to_sign_in()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var (userId, owner) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var authenticator = new SoftwareAuthenticator();
        (await RegisterAsync(owner, authenticator)).EnsureSuccessStatusCode();
        await using (var db = server.Database.CreateDbContext())
        {
            // A user who signs in only with this passkey.
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(u => u.SetProperty(x => x.PasswordHash, string.Empty), Ct);
        }

        try
        {
            var onlyWay = await owner.DeleteAsync(new Uri($"/api/auth/passkeys/{authenticator.Id}", UriKind.Relative), Ct);
            await SetPasskeysAsync(admin, enabled: false);
            var removed = await owner.DeleteAsync(new Uri($"/api/auth/passkeys/{authenticator.Id}", UriKind.Relative), Ct);

            Assert.Equal(HttpStatusCode.Conflict, onlyWay.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        }
        finally
        {
            await SetPasskeysAsync(admin, enabled: true);
            owner.Dispose();
        }
    }

    private static async Task SetPasskeysAsync(HttpClient admin, bool enabled) =>
        (await admin.PatchAsJsonAsync("/api/admin/settings", new { passkeysEnabled = enabled }, Ct)).EnsureSuccessStatusCode();

    private sealed record Settings(bool McpEnabled, bool PasskeysEnabled);

    private sealed record Status(bool Enabled);
}
