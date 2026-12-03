using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Users;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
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

        var setupToken = await StoredTokenAsync(server, ct);
        var password = TestPasswords.Make("correct horse battery");

        var invalid = await anonymous.PostAsJsonAsync("/api/setup/admin", new { setupToken, userName = "has space", password = TestPasswords.TooShort() }, ct);
        var noToken = await anonymous.PostAsJsonAsync("/api/setup/admin", new { userName = "admin", password }, ct);
        var wrongToken = await anonymous.PostAsJsonAsync("/api/setup/admin", new { setupToken = SetupTokens.Generate(), userName = "admin", password }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, noToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, wrongToken.StatusCode);
        Assert.True((await anonymous.GetFromJsonAsync<Session>("/api/auth/session", ct))!.SetupRequired);

        // Two browsers racing through the assistant: exactly one admin is created. The token is typed loosely.
        using var other = server.CreateClient();
        var typed = " " + setupToken.Replace("-", "", StringComparison.Ordinal).ToLowerInvariant();
        var responses = await Task.WhenAll(
            anonymous.PostAsJsonAsync("/api/setup/admin", new { setupToken = typed, userName = "Admin", displayName = "Ada Admin", password }, ct),
            other.PostAsJsonAsync("/api/setup/admin", new { setupToken, userName = "intruder", password }, ct));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        await using var db = server.Database.CreateDbContext();
        var admin = await db.Users.SingleAsync(ct);
        Assert.False(await db.SetupTokens.AnyAsync(ct)); // used up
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

    [Fact]
    public async Task The_token_is_generated_once_and_logged_at_startup()
    {
        await using var fresh = new LydiusTestServer();
        await fresh.InitializeAsync();
        var logs = new CollectingLoggerProvider();
        await using var logged = fresh.WithWebHostBuilder(b => b.ConfigureLogging(l => l.AddProvider(logs)));
        var ct = TestContext.Current.CancellationToken;

        using var client = logged.CreateClient(); // starts the host, which announces the token
        await client.GetFromJsonAsync<Session>("/api/auth/session", ct);
        var token = await StoredTokenAsync(fresh, ct);

        var announcements = logs.Messages.Where(m => m.Contains(token, StringComparison.Ordinal)).ToList();
        Assert.Single(announcements); // the session call found the token there and did not log it again
        Assert.Contains("setup token", announcements[0], StringComparison.Ordinal);
        Assert.Matches("^[A-Z2-9]{4}(-[A-Z2-9]{4}){4}$", token);
    }

    [Fact]
    public async Task A_configured_token_is_used_instead_and_not_logged()
    {
        await using var fresh = new LydiusTestServer();
        await fresh.InitializeAsync();
        var configured = SetupTokens.Generate();
        var logs = new CollectingLoggerProvider();
        await using var host = fresh.WithWebHostBuilder(b => b
            .UseSetting("Lydius:SetupToken", configured)
            .ConfigureLogging(l => l.AddProvider(logs)));
        var ct = TestContext.Current.CancellationToken;
        using var client = host.CreateClient();
        await client.GetFromJsonAsync<Session>("/api/auth/session", ct);
        var password = TestPasswords.Make("correct horse battery");

        var created = await client.PostAsJsonAsync("/api/setup/admin", new { setupToken = configured, userName = "admin", password }, ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Contains(logs.Messages, m => m.Contains("Lydius:SetupToken", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Messages, m => m.Contains(configured, StringComparison.Ordinal));
        await using var db = fresh.Database.CreateDbContext();
        Assert.False(await db.SetupTokens.AnyAsync(ct));
    }

    private static async Task<string> StoredTokenAsync(LydiusTestServer server, CancellationToken ct)
    {
        await using var db = server.Database.CreateDbContext();
        return await db.SetupTokens.Select(t => t.Token).SingleAsync(ct);
    }

    private sealed record Session(SessionUser? User, bool SetupRequired);

    private sealed record SessionUser(Guid Id, string UserName, string? DisplayName, bool IsAdmin);
}

/// <summary>Keeps every log message, for tests that check what the server logs.</summary>
internal sealed class CollectingLoggerProvider : ILoggerProvider
{
    private readonly List<string> messages = [];

    public IReadOnlyList<string> Messages
    {
        get
        {
            lock (messages)
            {
                return [.. messages];
            }
        }
    }

    public ILogger CreateLogger(string categoryName) => new Logger(this);

    public void Dispose()
    {
    }

    private sealed class Logger(CollectingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (provider.messages)
            {
                provider.messages.Add(formatter(state, exception));
            }
        }
    }
}
