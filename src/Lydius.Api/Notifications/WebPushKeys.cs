using System.Buffers.Text;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Api.Notifications;

/// <summary>The server's VAPID key pair (ADR 0028): created in the database the first time it is needed, then shared by every replica.</summary>
internal sealed class WebPushKeys(LydiusDbContext db, TimeProvider time)
{
    public async Task<WebPushKeyPair> GetAsync(CancellationToken ct)
    {
        if (await FindAsync(ct) is { } existing)
        {
            return existing;
        }

        var created = WebPushCrypto.CreateKeyPair();
        db.WebPushKeys.Add(new WebPushKey
        {
            PublicKey = Base64Url.EncodeToString(created.PublicKey),
            PrivateKey = Base64Url.EncodeToString(created.PrivateKey),
            CreatedAt = time.GetUtcNow(),
        });
        try
        {
            await db.SaveChangesAsync(ct);
            return created;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another replica created it first: use theirs.
            db.ChangeTracker.Clear();
            return await FindAsync(ct) ?? throw new InvalidOperationException("The web push key disappeared.", ex);
        }
    }

    private async Task<WebPushKeyPair?> FindAsync(CancellationToken ct)
    {
        var row = await db.WebPushKeys.AsNoTracking().SingleOrDefaultAsync(k => k.Id == WebPushKey.SingletonId, ct);
        return row is null ? null : new WebPushKeyPair(Base64Url.DecodeFromChars(row.PublicKey), Base64Url.DecodeFromChars(row.PrivateKey));
    }
}
