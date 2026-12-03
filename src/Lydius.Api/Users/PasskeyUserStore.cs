using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Users;

/// <summary>
/// The read side of ASP.NET Core Identity's user store, so its WebAuthn <see cref="PasskeyHandler{TUser}"/> can look up
/// users and their passkeys (ADR 0017). Lydius changes users and passkeys itself (<see cref="UserAccounts"/>,
/// <see cref="PasskeyEndpoints"/>), so every write here is unsupported: nothing in Identity may change a user behind
/// the rules those enforce.
/// </summary>
internal sealed class PasskeyUserStore(LydiusDbContext db) : IUserPasskeyStore<User>
{
    public Task<string> GetUserIdAsync(User user, CancellationToken cancellationToken) => Task.FromResult(user.Id.ToString());

    public Task<string?> GetUserNameAsync(User user, CancellationToken cancellationToken) => Task.FromResult<string?>(user.UserName);

    public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.NormalizedUserName);

    public async Task<User?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
        Guid.TryParse(userId, out var id) ? await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken) : null;

    public Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
    {
        // Identity normalizes to upper case; Lydius stores lower case.
        var normalized = UserAccounts.Normalize(normalizedUserName);
        return db.Users.SingleOrDefaultAsync(u => u.NormalizedUserName == normalized, cancellationToken);
    }

    public async Task<IList<UserPasskeyInfo>> GetPasskeysAsync(User user, CancellationToken cancellationToken) =>
        (await db.UserPasskeys.AsNoTracking().Where(p => p.UserId == user.Id).ToListAsync(cancellationToken))
        .Select(ToInfo)
        .ToList();

    public async Task<User?> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
    {
        var userId = await db.UserPasskeys
            .Where(p => p.CredentialId == credentialId)
            .Select(p => (Guid?)p.UserId)
            .SingleOrDefaultAsync(cancellationToken);
        return userId is null ? null : await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<UserPasskeyInfo?> FindPasskeyAsync(User user, byte[] credentialId, CancellationToken cancellationToken)
    {
        var passkey = await db.UserPasskeys.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == user.Id && p.CredentialId == credentialId, cancellationToken);
        return passkey is null ? null : ToInfo(passkey);
    }

    public static UserPasskeyInfo ToInfo(UserPasskey passkey) =>
        new(
            passkey.CredentialId,
            passkey.PublicKey,
            passkey.CreatedAt,
            (uint)passkey.SignCount,
            passkey.Transports,
            passkey.IsUserVerified,
            passkey.IsBackupEligible,
            passkey.IsBackedUp,
            passkey.AttestationObject,
            passkey.ClientDataJson)
        {
            Name = passkey.Name,
        };

    public Task SetUserNameAsync(User user, string? userName, CancellationToken cancellationToken) => throw ReadOnly();

    public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken cancellationToken) => throw ReadOnly();

    public Task<IdentityResult> CreateAsync(User user, CancellationToken cancellationToken) => throw ReadOnly();

    public Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken) => throw ReadOnly();

    public Task<IdentityResult> DeleteAsync(User user, CancellationToken cancellationToken) => throw ReadOnly();

    public Task AddOrUpdatePasskeyAsync(User user, UserPasskeyInfo passkey, CancellationToken cancellationToken) => throw ReadOnly();

    public Task RemovePasskeyAsync(User user, byte[] credentialId, CancellationToken cancellationToken) => throw ReadOnly();

    public void Dispose()
    {
        // The DbContext belongs to the request scope.
    }

    private static NotSupportedException ReadOnly() =>
        new("Lydius changes users and passkeys through its own endpoints, not through ASP.NET Core Identity.");
}
