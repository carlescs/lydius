using System.Security.Cryptography;
using System.Text;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>
/// The token the setup assistant asks for before it creates the first admin (ADR 0013). It comes from
/// <c>Lydius:SetupToken</c> when that is set; otherwise one is generated once, stored in <c>setup_tokens</c> so every API
/// replica uses the same one, and written to the log. Whoever can read the server's log or configuration can complete
/// setup; someone who can only reach the dashboard cannot.
/// </summary>
internal sealed partial class SetupTokens(LydiusDbContext db, IConfiguration configuration, TimeProvider time, ILogger<SetupTokens> logger)
{
    public const string ConfigurationKey = "Lydius:SetupToken";

    // No 0/O or 1/I/L, so the token survives being read off a terminal and typed in.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int Groups = 5;
    private const int GroupLength = 4;

    private string? Configured => configuration[ConfigurationKey] is { Length: > 0 } value ? value.Trim() : null;

    /// <summary>
    /// Makes sure a token exists and logs it. Call while the server has no users; <paramref name="always"/> logs it even
    /// when it was generated earlier (at startup), otherwise only when this call generated it.
    /// </summary>
    public async Task EnsureAsync(bool always, CancellationToken ct)
    {
        if (Configured is not null)
        {
            if (always)
            {
                LogConfigured(logger, ConfigurationKey);
            }

            return;
        }

        var candidate = Generate();
        // Only one replica's insert wins; everyone then reads and logs the same token.
        var inserted = await db.Database.ExecuteSqlAsync(
            $"""INSERT INTO setup_tokens ("Id", "Token", "CreatedAt") VALUES ({SetupToken.SingletonId}, {candidate}, {time.GetUtcNow()}) ON CONFLICT DO NOTHING""",
            ct);
        if (inserted > 0 || always)
        {
            var token = await db.SetupTokens.AsNoTracking().Select(t => t.Token).SingleAsync(ct);
            LogToken(logger, token);
        }
    }

    /// <summary>True when <paramref name="presented"/> is the setup token, ignoring case, spaces and dashes.</summary>
    public async Task<bool> CheckAsync(string? presented, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(presented))
        {
            return false;
        }

        var expected = Configured ?? await db.SetupTokens.AsNoTracking().Select(t => t.Token).SingleOrDefaultAsync(ct);
        return expected is not null && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(presented))),
            SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(expected))));
    }

    /// <summary>Setup is done: the token must never work again.</summary>
    public Task<int> DeleteAsync(CancellationToken ct) => db.SetupTokens.ExecuteDeleteAsync(ct);

    internal static string Normalize(string token) =>
        new([.. token.Where(c => c is not ('-' or ' ')).Select(char.ToUpperInvariant)]);

    /// <summary>20 characters from a 31-letter alphabet: about 99 bits, in groups of four.</summary>
    internal static string Generate() =>
        string.Join('-', Enumerable.Range(0, Groups).Select(_ => RandomNumberGenerator.GetString(Alphabet, GroupLength)));

    [LoggerMessage(Level = LogLevel.Warning, Message =
        "Lydius has no users yet. Open the dashboard and enter this setup token to create the first admin: {SetupToken}")]
    private static partial void LogToken(ILogger logger, string setupToken);

    [LoggerMessage(Level = LogLevel.Warning, Message =
        "Lydius has no users yet. Open the dashboard and enter the setup token from the {Setting} setting to create the first admin.")]
    private static partial void LogConfigured(ILogger logger, string setting);
}

/// <summary>At startup, while the server has no users, logs the setup token (generating it if needed).</summary>
internal sealed partial class SetupTokenAnnouncer(IServiceScopeFactory scopes, ILogger<SetupTokenAnnouncer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            if (!await services.GetRequiredService<UserAccounts>().AnyAsync(stoppingToken))
            {
                await services.GetRequiredService<SetupTokens>().EnsureAsync(always: true, stoppingToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Not fatal: the token is generated and logged as soon as the dashboard asks for the session.
            LogFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message =
        "Could not check whether setup is needed at startup; the setup token will be logged when the dashboard first loads.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
