using System.Net;
using System.Net.Http.Json;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;

namespace Lydius.Api.Tests;

public sealed class UserTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static readonly string Password = TestPasswords.Make("correct horse battery");

    [Fact]
    public async Task Signs_in_ignoring_the_case_of_the_name_and_signs_out()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"Mixed-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        using var client = server.CreateClient();

        var wrong = await client.PostAsJsonAsync("/api/auth/sign-in", new { userName = name, password = TestPasswords.Make("wrong password") }, ct);
        var unknown = await client.PostAsJsonAsync("/api/auth/sign-in", new { userName = "nobody", password = Password }, ct);
        var ok = await client.PostAsJsonAsync("/api/auth/sign-in", new { userName = name.ToUpperInvariant(), password = Password }, ct);

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains(ok.Headers.GetValues("Set-Cookie"), c => c.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && c.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(name, (await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.UserName);

        await client.PostAsync(new Uri("/api/auth/sign-out", UriKind.Relative), null, ct);

        var session = await client.GetFromJsonAsync<Session>("/api/auth/session", ct);
        Assert.Null(session!.User);
        Assert.False(session.SetupRequired);
    }

    [Fact]
    public async Task Admin_endpoints_take_a_signed_in_admin_but_not_other_users()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, admin) = await server.CreateSignedInUserAsync(isAdmin: true);
        var (_, member) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var anonymous = server.CreateClient();

        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/admin/projects", new { name = $"p-{Guid.NewGuid():N}" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsJsonAsync("/api/admin/projects", new { name = "x" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);
        admin.Dispose();
        member.Dispose();
    }

    [Fact]
    public async Task Admins_create_users_with_unique_names_and_valid_passwords()
    {
        var ct = TestContext.Current.CancellationToken;
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var name = $"new-{Guid.NewGuid():N}";

        var created = await admin.PostAsJsonAsync("/api/admin/users", new { userName = name, displayName = " New User ", password = Password }, ct);
        var duplicate = await admin.PostAsJsonAsync("/api/admin/users", new { userName = name.ToUpperInvariant(), password = Password }, ct);
        var shortPassword = await admin.PostAsJsonAsync("/api/admin/users", new { userName = "other", password = TestPasswords.TooShort() }, ct);
        var badName = await admin.PostAsJsonAsync("/api/admin/users", new { userName = "with space", password = Password }, ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var summary = await created.Content.ReadFromJsonAsync<UserSummary>(ct);
        Assert.Equal("New User", summary!.DisplayName);
        Assert.False(summary.IsAdmin);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode);
        var list = await admin.GetFromJsonAsync<UserSummary[]>("/api/admin/users", ct);
        Assert.Contains(list!, u => u.Id == summary.Id);
    }

    [Fact]
    public async Task Admins_cannot_demote_or_delete_themselves()
    {
        var ct = TestContext.Current.CancellationToken;
        var (id, admin) = await server.CreateSignedInUserAsync(isAdmin: true);

        var demote = await admin.PatchAsJsonAsync($"/api/admin/users/{id}", new { isAdmin = false }, ct);
        var delete = await admin.DeleteAsync(new Uri($"/api/admin/users/{id}", UriKind.Relative), ct);

        Assert.Equal(HttpStatusCode.Conflict, demote.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        admin.Dispose();
    }

    [Fact]
    public async Task Promotion_and_demotion_take_effect_on_existing_sessions()
    {
        var ct = TestContext.Current.CancellationToken;
        using var adminKey = server.CreateClient(LydiusTestServer.AdminKey);
        var (id, client) = await server.CreateSignedInUserAsync(isAdmin: false);
        await server.CreateUserAsync($"keep-{Guid.NewGuid():N}", Password, isAdmin: true); // so demoting is allowed

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);
        var promoted = await adminKey.PatchAsJsonAsync($"/api/admin/users/{id}", new { isAdmin = true, displayName = "Promoted" }, ct);
        Assert.True((await promoted.Content.ReadFromJsonAsync<UserSummary>(ct))!.IsAdmin);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);

        await adminKey.PatchAsJsonAsync($"/api/admin/users/{id}", new { isAdmin = false }, ct);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(new Uri("/api/admin/users", UriKind.Relative), ct)).StatusCode);
        client.Dispose();
    }

    [Fact]
    public async Task Deleting_a_user_or_resetting_their_password_ends_their_sessions()
    {
        var ct = TestContext.Current.CancellationToken;
        using var adminKey = server.CreateClient(LydiusTestServer.AdminKey);
        var (resetId, reset) = await server.CreateSignedInUserAsync(isAdmin: false);
        var (deletedId, deleted) = await server.CreateSignedInUserAsync(isAdmin: false);

        Assert.Equal(HttpStatusCode.NoContent, (await adminKey.PostAsJsonAsync($"/api/admin/users/{resetId}/password", new { password = TestPasswords.Make("a brand new password") }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await adminKey.DeleteAsync(new Uri($"/api/admin/users/{deletedId}", UriKind.Relative), ct)).StatusCode);

        Assert.Null((await reset.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User);
        Assert.Null((await deleted.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User);
        Assert.Equal(HttpStatusCode.NotFound, (await adminKey.DeleteAsync(new Uri($"/api/admin/users/{deletedId}", UriKind.Relative), ct)).StatusCode);
        reset.Dispose();
        deleted.Dispose();
    }

    [Fact]
    public async Task The_last_admin_cannot_be_demoted_or_deleted()
    {
        await using var fresh = new LydiusTestServer();
        await fresh.InitializeAsync();
        var ct = TestContext.Current.CancellationToken;
        var onlyAdmin = await fresh.CreateUserAsync("only-admin", Password, isAdmin: true);
        using var adminKey = fresh.CreateClient(LydiusTestServer.AdminKey);

        Assert.Equal(HttpStatusCode.Conflict, (await adminKey.PatchAsJsonAsync($"/api/admin/users/{onlyAdmin}", new { isAdmin = false }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await adminKey.DeleteAsync(new Uri($"/api/admin/users/{onlyAdmin}", UriKind.Relative), ct)).StatusCode);
    }

    [Fact]
    public async Task Users_change_their_own_password_with_the_current_one()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"pw-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        using var client = await server.SignInAsync(name, Password);
        using var otherDevice = await server.SignInAsync(name, Password);
        using var anonymous = server.CreateClient();

        var wrongCurrent = await client.PostAsJsonAsync("/api/auth/password", new { currentPassword = TestPasswords.Make("nope nope nope"), newPassword = TestPasswords.Make("another password") }, ct);
        var notSignedIn = await anonymous.PostAsJsonAsync("/api/auth/password", new { currentPassword = Password, newPassword = TestPasswords.Make("another password") }, ct);
        var changed = await client.PostAsJsonAsync("/api/auth/password", new { currentPassword = Password, newPassword = TestPasswords.Make("another password") }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrent.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, notSignedIn.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.NotNull((await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User); // this session continues
        Assert.Null((await otherDevice.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User); // others end
        using var again = await server.SignInAsync(name, TestPasswords.Make("another password"));
    }

    [Fact]
    public async Task Users_choose_their_own_theme()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"theme-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        using var client = await server.SignInAsync(name, Password);
        using var otherDevice = await server.SignInAsync(name, Password);
        using var anonymous = server.CreateClient();

        Assert.Equal("system", (await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Theme);

        var invalid = await client.PutAsJsonAsync("/api/auth/preferences", new { theme = "purple" }, ct);
        var missing = await client.PutAsJsonAsync("/api/auth/preferences", new { }, ct);
        var notSignedIn = await anonymous.PutAsJsonAsync("/api/auth/preferences", new { theme = "dark" }, ct);
        var changed = await client.PutAsJsonAsync("/api/auth/preferences", new { theme = "dark" }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, notSignedIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal("dark", (await changed.Content.ReadFromJsonAsync<SessionUser>(ct))!.Theme);
        Assert.Equal("dark", (await otherDevice.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Theme); // follows the user
    }

    [Fact]
    public async Task Users_choose_the_projects_the_overview_chart_hides()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"overview-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        var (first, _) = await server.CreateProjectAsync();
        var (second, _) = await server.CreateProjectAsync();
        using var client = await server.SignInAsync(name, Password);
        using var otherDevice = await server.SignInAsync(name, Password);

        Assert.Empty((await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Overview.HiddenProjects);

        // Unknown projects and repeats are dropped; the theme stays.
        var changed = await client.PutAsJsonAsync(
            "/api/auth/preferences", new { overview = new { hiddenProjects = new[] { first, Guid.NewGuid(), second, first } } }, ct);

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var user = (await changed.Content.ReadFromJsonAsync<SessionUser>(ct))!;
        Assert.Equal([first, second], user.Overview.HiddenProjects);
        Assert.Equal("system", user.Theme);
        Assert.Equal([first, second], (await otherDevice.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Overview.HiddenProjects);

        // Other preferences leave the list alone; an empty list shows every project again.
        await client.PutAsJsonAsync("/api/auth/preferences", new { theme = "dark" }, ct);
        Assert.Equal([first, second], (await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Overview.HiddenProjects);
        var cleared = await client.PutAsJsonAsync("/api/auth/preferences", new { overview = new { hiddenProjects = Array.Empty<Guid>() } }, ct);
        Assert.Empty((await cleared.Content.ReadFromJsonAsync<SessionUser>(ct))!.Overview.HiddenProjects);
    }

    [Fact]
    public async Task Users_arrange_their_own_overview()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"layout-{Guid.NewGuid():N}";
        var otherName = $"layout-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        await server.CreateUserAsync(otherName, Password);
        using var client = await server.SignInAsync(name, Password);
        using var otherDevice = await server.SignInAsync(name, Password);
        using var otherUser = await server.SignInAsync(otherName, Password);
        async Task<OverviewPreferences> OverviewOf(HttpClient c) =>
            (await c.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!.Overview;
        // A half, then a third, and a hidden panel.
        Panel[] layout = [new("scans", 0, 0, 3, 2, false), new("projects", 3, 0, 2, 4, false), new("recent", 0, 0, 6, 1, true)];

        Assert.Empty((await OverviewOf(client)).Layout);

        var saved = await client.PutAsJsonAsync("/api/auth/preferences", new { overview = new { layout } }, ct);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(layout, (await saved.Content.ReadFromJsonAsync<SessionUser>(ct))!.Overview.Layout);
        Assert.Equal(layout, (await OverviewOf(otherDevice)).Layout);
        Assert.Empty((await OverviewOf(otherUser)).Layout);

        // Other preferences leave the layout alone; an empty one goes back to the default.
        await client.PutAsJsonAsync("/api/auth/preferences", new { overview = new { hiddenProjects = Array.Empty<Guid>() } }, ct);
        Assert.Equal(layout, (await OverviewOf(client)).Layout);
        await client.PutAsJsonAsync("/api/auth/preferences", new { overview = new { layout = Array.Empty<Panel>() } }, ct);
        Assert.Empty((await OverviewOf(client)).Layout);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"x":0,"y":0,"w":2,"h":1}""")] // no id
    [InlineData("""{"id":"","x":0,"y":0,"w":2,"h":1}""")]
    [InlineData("""{"id":"Scans","x":0,"y":0,"w":2,"h":1}""")]
    [InlineData("""{"id":"a","x":0,"y":0,"w":2,"h":1},{"id":"a","x":2,"y":0,"w":2,"h":1}""")]
    [InlineData("""{"id":"a","x":0,"y":0,"w":5,"h":1}""")]
    [InlineData("""{"id":"a","x":0,"y":0,"w":2,"h":0}""")]
    [InlineData("""{"id":"a","x":0,"y":0,"w":2,"h":5}""")]
    [InlineData("""{"id":"a","x":1,"y":0,"w":2,"h":1}""")]
    [InlineData("""{"id":"a","x":4,"y":0,"w":3,"h":1}""")]
    [InlineData("""{"id":"a","x":0,"y":-1,"w":2,"h":1}""")]
    [InlineData("""{"id":"a","x":0,"y":5000,"w":2,"h":1}""")]
    public async Task Rejects_invalid_overview_layouts(string panels)
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"layout-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        using var client = await server.SignInAsync(name, Password);
        using var body = new StringContent($$$"""{"theme":"dark","overview":{"layout":[{{{panels}}}]}}""", System.Text.Encoding.UTF8, "application/json");

        var response = await client.PutAsync("/api/auth/preferences", body, ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var user = (await client.GetFromJsonAsync<Session>("/api/auth/session", ct))!.User!;
        Assert.Equal("system", user.Theme); // nothing was saved
        Assert.Empty(user.Overview.Layout);
    }

    [Fact]
    public async Task Rejects_an_overview_with_too_many_panels()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = $"layout-{Guid.NewGuid():N}";
        await server.CreateUserAsync(name, Password);
        using var client = await server.SignInAsync(name, Password);
        var layout = Enumerable.Range(0, 33).Select(i => new Panel($"p{i}", 0, i, 2, 1, false));

        var response = await client.PutAsJsonAsync("/api/auth/preferences", new { overview = new { layout } }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Sign_in_attempts_are_rate_limited()
    {
        using var limited = server.WithWebHostBuilder(b => b.UseSetting("Lydius:SignInAttemptsPerMinute", "2"));
        using var client = limited.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await client.PostAsJsonAsync("/api/auth/sign-in", new { userName = "x", password = TestPasswords.Make("wrong password") }, ct)).StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }

    private sealed record Session(SessionUser? User, bool SetupRequired);

    private sealed record SessionUser(Guid Id, string UserName, string? DisplayName, bool IsAdmin, string Theme, OverviewPreferences Overview);

    private sealed record OverviewPreferences(IReadOnlyList<Guid> HiddenProjects, IReadOnlyList<Panel> Layout);

    private sealed record Panel(string Id, int X, int Y, int W, int H, bool Hidden);

    private sealed record UserSummary(Guid Id, string UserName, string? DisplayName, bool IsAdmin);
}
