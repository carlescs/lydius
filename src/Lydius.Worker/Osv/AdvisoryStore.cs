using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Worker.Osv;

/// <summary>Writes synced advisories and sync progress to PostgreSQL.</summary>
internal sealed class AdvisoryStore(LydiusDbContext db, TimeProvider time)
{
    /// <summary>Replaces each advisory (and its packages) with the given version.</summary>
    public async Task UpsertAsync(IReadOnlyCollection<OsvAdvisory> advisories, CancellationToken ct)
    {
        if (advisories.Count == 0)
        {
            return;
        }

        // The same id can appear twice in one batch (e.g. listed twice in modified_id.csv): last one wins.
        var entities = advisories
            .GroupBy(a => a.Id, StringComparer.Ordinal)
            .Select(g => AdvisoryMapper.ToEntity(g.MaxBy(a => a.Modified)!))
            .ToList();
        var ids = entities.Select(e => e.Id).ToList();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Advisories.Where(a => ids.Contains(a.Id)).ExecuteDeleteAsync(ct); // packages cascade
        db.Advisories.AddRange(entities);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        db.ChangeTracker.Clear();
    }

    public async Task<DateTimeOffset?> GetLastModifiedAsync(Ecosystem ecosystem, CancellationToken ct) =>
        await db.AdvisorySyncStates
            .Where(s => s.Ecosystem == ecosystem)
            .Select(s => (DateTimeOffset?)s.LastModified)
            .SingleOrDefaultAsync(ct);

    public async Task SaveProgressAsync(Ecosystem ecosystem, DateTimeOffset lastModified, CancellationToken ct)
    {
        var state = await db.AdvisorySyncStates.FindAsync([ecosystem], ct);
        if (state is null)
        {
            state = new AdvisorySyncState { Ecosystem = ecosystem };
            db.AdvisorySyncStates.Add(state);
        }

        state.LastModified = lastModified.ToUniversalTime();
        state.LastSyncedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }
}
