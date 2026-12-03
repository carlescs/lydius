using System.Net;
using System.Net.Http.Json;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>The first-run assistant. Own fixture: these tests need a server with no users.</summary>
public sealed class SetupTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    [Fact]
    public async Task Setup_creates_the_first_admin_once_and_signs_them_in()
    {
        var ct = TestContext.Current.CancellationToken;
        using var anonymous = server.CreateClient();
        Assert.True((await anonymous.GetFromJsonAsync<Session>("/api/auth/session", ct))!.SetupRequired);

        var invalid = await anonymous.PostAsJsonAsync("/api/setup/admin", new { userName = "has space", password = TestPasswords.TooShort() }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True((await anonymous.GetFromJsonAsync<Session>("/api/auth/session", ct))!.SetupRequired);

        // Two browsers racing through the assistant: exactly one admin is created.
        using var other = server.CreateClient();
        var responses = await Task.WhenAll(
            anonymous.PostAsJsonAsync("/api/setup/admin", new { userName = "Admin", displayName = "Ada Admin", password = TestPasswords.Make("correct horse battery") }, ct),
            other.PostAsJsonAsync("/api/setup/admin", new { userName = "intruder", password = TestPasswords.Make("correct horse battery") }, ct));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        await using var db = server.Database.CreateDbContext();
        var admin = await db.Users.SingleAsync(ct);
        Assert.True(admin.IsAdmin);
        Assert.DoesNotContain(TestPasswords.Make("correct horse battery"), admin.PasswordHash, StringComparison.Ordinal);

        var winner = responses[0].StatusCode == HttpStatusCode.Created ? anonymous : other;
        var session = await winner.GetFromJsonAsync<Session>("/api/auth/session", ct);
        Assert.False(session!.SetupRequired);
        Assert.Equal(admin.UserName, session.User!.UserName);
        Assert.True(session.User.IsAdmin);

        // Once done, the assistant is closed and the anonymous session says so.
        using var later = server.CreateClient();
        Assert.False((await later.GetFromJsonAsync<Session>("/api/auth/session", ct))!.SetupRequired);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await later.PostAsJsonAsync("/api/setup/admin", new { userName = "late", password = TestPasswords.Make("correct horse battery") }, ct)).StatusCode);
    }

    private sealed record Session(SessionUser? User, bool SetupRequired);

    private sealed record SessionUser(Guid Id, string UserName, string? DisplayName, bool IsAdmin);
}
