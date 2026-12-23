using System.Security.Claims;
using Lydius.Api.Settings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>The signed-in user as the dashboard sees it.</summary>
/// <remarks><see cref="HasPassword"/> is false for users created at their first OpenID Connect sign-in until they set one (ADR 0053).</remarks>
public sealed record CurrentUser(Guid Id, string UserName, string? DisplayName, bool IsAdmin, string Theme, NotificationPreferences Notifications, OverviewPreferences Overview, bool HasPassword);

/// <summary>Which events the user's devices are notified of (ADR 0028).</summary>
public sealed record NotificationPreferences(bool MainGateFailed, bool MergeRequestGateFailed);

/// <summary>
/// How the user set up the overview page: the projects hidden from its table (ADR 0042) and where its panels are
/// (ADR 0080; empty for the default layout).
/// </summary>
public sealed record OverviewPreferences(IReadOnlyList<Guid> HiddenProjects, IReadOnlyList<OverviewPanel> Layout);

/// <summary>A user in the admin list.</summary>
public sealed record UserSummary(
    Guid Id, string UserName, string? DisplayName, bool IsAdmin, DateTimeOffset CreatedAt, DateTimeOffset? LastSignInAt);

/// <summary>
/// Validation, password hashing and the rules every change to users follows (names unique ignoring case, at least one
/// admin left). Changes that could leave no admin run under one PostgreSQL advisory lock, so they cannot race.
/// </summary>
internal sealed class UserAccounts(LydiusDbContext db, TimeProvider time)
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 256;
    public const int MaxUserNameLength = 100;
    public const int MaxDisplayNameLength = 200;

    private static readonly PasswordHasher<User> Hasher = new();

    public static string Normalize(string userName) => userName.Trim().ToLowerInvariant();

    public static CurrentUser ToCurrentUser(User user) => new(
        user.Id,
        user.UserName,
        user.DisplayName,
        user.IsAdmin,
        user.Theme,
        new NotificationPreferences(user.NotifyMainGateFailed, user.NotifyMergeRequestGateFailed),
        new OverviewPreferences(user.HiddenOverviewProjectIds, user.OverviewLayout ?? []),
        HasPassword(user));

    /// <summary>Users created by an OpenID Connect sign-in have no password (an empty hash) until they set one.</summary>
    public static bool HasPassword(User user) => user.PasswordHash.Length > 0;

    public static UserSummary ToSummary(User user) =>
        new(user.Id, user.UserName, user.DisplayName, user.IsAdmin, user.CreatedAt, user.LastSignInAt);

    /// <summary>Letters, digits and <c>. _ - @</c>; no spaces, so names are easy to type and to tell apart.</summary>
    public static void ValidateUserName(string? userName, Dictionary<string, string[]> errors)
    {
        var name = userName?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxUserNameLength
            || !name.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-' or '@'))
        {
            errors["userName"] = [$"1 to {MaxUserNameLength} letters, digits or . _ - @ are required."];
        }
    }

    public static void ValidateDisplayName(string? displayName, Dictionary<string, string[]> errors)
    {
        if (displayName is not null && displayName.Trim().Length > MaxDisplayNameLength)
        {
            errors["displayName"] = [$"At most {MaxDisplayNameLength} characters."];
        }
    }

    public static void ValidatePassword(string? password, Dictionary<string, string[]> errors, string field = "password")
    {
        if (password is null || password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
        {
            errors[field] = [$"{MinPasswordLength} to {MaxPasswordLength} characters are required."];
        }
        else if (string.IsNullOrWhiteSpace(password))
        {
            errors[field] = ["A password cannot be only spaces."];
        }
    }

    public static string? CleanDisplayName(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();

    public Task<bool> AnyAsync(CancellationToken ct) => db.Users.AnyAsync(ct);

    public Task<bool> NameTakenAsync(string userName, CancellationToken ct)
    {
        var normalized = Normalize(userName);
        return db.Users.AnyAsync(u => u.NormalizedUserName == normalized, ct);
    }

    public User NewUser(string userName, string? displayName, string password, bool isAdmin)
    {
        var now = time.GetUtcNow();
        var user = new User
        {
            Id = Guid.CreateVersion7(now),
            UserName = userName.Trim(),
            NormalizedUserName = Normalize(userName),
            DisplayName = CleanDisplayName(displayName),
            PasswordHash = string.Empty,
            SecurityStamp = NewStamp(),
            IsAdmin = isAdmin,
            CreatedAt = now,
        };
        user.PasswordHash = Hasher.HashPassword(user, password);
        return user;
    }

    /// <summary>A user without a password, created at their first sign-in with an OpenID Connect provider (ADR 0053).</summary>
    public User NewExternalUser(string userName, string? displayName)
    {
        var now = time.GetUtcNow();
        return new User
        {
            Id = Guid.CreateVersion7(now),
            UserName = userName.Trim(),
            NormalizedUserName = Normalize(userName),
            DisplayName = CleanDisplayName(displayName),
            PasswordHash = string.Empty,
            SecurityStamp = NewStamp(),
            IsAdmin = false,
            CreatedAt = now,
        };
    }

    /// <summary>
    /// True when the user can still sign in without the connection or passkey about to be removed: a password, another
    /// passkey (while passkeys are on; ADR 0054) or another connected provider. Keeps people from locking themselves out.
    /// </summary>
    public static async Task<bool> HasOtherSignInAsync(LydiusDbContext db, User user, Guid? exceptProviderId, byte[]? exceptPasskey, CancellationToken ct) =>
        HasPassword(user)
        || await db.UserExternalLogins.AnyAsync(l => l.UserId == user.Id && l.ProviderId != exceptProviderId, ct)
        || (await ServerSettingsStore.PasskeysEnabledAsync(db, ct)
            && await db.UserPasskeys.AnyAsync(p => p.UserId == user.Id && p.CredentialId != exceptPasskey, ct));

    public static void SetPassword(User user, string password)
    {
        user.PasswordHash = Hasher.HashPassword(user, password);
        RenewSecurityStamp(user);
    }

    /// <summary>Ends every session of the user but the ones signed in again afterwards.</summary>
    public static void RenewSecurityStamp(User user) => user.SecurityStamp = NewStamp();

    /// <summary>The user for these credentials, or null. Upgrades the stored hash when the hasher asks for it.</summary>
    public async Task<User?> VerifyAsync(string? userName, string? password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password) || password.Length > MaxPasswordLength)
        {
            return null;
        }

        var normalized = Normalize(userName);
        var user = await db.Users.SingleOrDefaultAsync(u => u.NormalizedUserName == normalized, ct);
        if (user is null)
        {
            // Hash anyway so an unknown name takes as long as a wrong password.
            Hasher.VerifyHashedPassword(DummyUser, DummyHash, password);
            return null;
        }

        switch (Hasher.VerifyHashedPassword(user, user.PasswordHash, password))
        {
            case PasswordVerificationResult.Success:
                return user;
            case PasswordVerificationResult.SuccessRehashNeeded:
                user.PasswordHash = Hasher.HashPassword(user, password);
                return user;
            default:
                return null;
        }
    }

    public static bool CheckPassword(User user, string? password) =>
        HasPassword(user) && !string.IsNullOrEmpty(password) && password.Length <= MaxPasswordLength
        && Hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    /// <summary>
    /// Serializes changes to users for the rest of the transaction: the first-admin setup and anything that could remove
    /// the last admin. Call inside a transaction.
    /// </summary>
    public Task LockAsync(CancellationToken ct) =>
        db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended('lydius:users', 0))", ct);

    /// <summary>True when users other than <paramref name="except"/> include an admin.</summary>
    public Task<bool> OtherAdminExistsAsync(Guid except, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.IsAdmin && u.Id != except, ct);

    /// <summary>The signed-in user's id, or null for anyone else (the admin key included).</summary>
    public static Guid? GetUserId(ClaimsPrincipal principal) =>
        principal.Identity?.AuthenticationType == Auth.LydiusAuthentication.CookieScheme
        && Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    private static string NewStamp() => Guid.NewGuid().ToString("N");

    // Only passed to the hasher, which ignores it; never stored.
    private static readonly User DummyUser = new()
    {
        UserName = string.Empty, NormalizedUserName = string.Empty, PasswordHash = string.Empty, SecurityStamp = string.Empty,
    };

    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, Guid.NewGuid().ToString());
}
