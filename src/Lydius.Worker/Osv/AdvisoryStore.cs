using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Worker.Osv;

/// <summary>Writes synced advisories and sync progress to PostgreSQL.</summary>
internal sealed class AdvisoryStore(LydiusDbContext db, TimeProvider time)
{
    /// <summary>Replaces each advisory (and its packages) with the given version, returning the ids that changed.</summary>
    public async Task<IReadOnlyList<string>> UpsertAsync(IReadOnlyCollection<OsvAdvisory> advisories, CancellationToken ct)
    {
        if (advisories.Count == 0)
        {
            return [];
        }

        // The same id can appear twice in one batch (e.g. listed twice in modified_id.csv): last one wins.
        var candidates = advisories
            .GroupBy(a => a.Id, StringComparer.Ordinal)
            .Select(g => AdvisoryMapper.ToEntity(g.MaxBy(a => a.Modified)!))
            .ToList();
        var ids = candidates.Select(e => e.Id).ToList();

        var existing = await db.Advisories
            .AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .Select(a => new { a.Id, a.Modified, a.Withdrawn })
            .ToDictionaryAsync(a => a.Id, StringComparer.Ordinal, ct);

        var entities = candidates
            .Where(e => !existing.TryGetValue(e.Id, out var cur)
                || !TimestampsEqual(cur.Modified, e.Modified)
                || !NullableTimestampsEqual(cur.Withdrawn, e.Withdrawn))
            .ToList();
        if (entities.Count == 0)
        {
            return [];
        }

        var changedIds = entities.Select(e => e.Id).ToList();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Advisories.Where(a => changedIds.Contains(a.Id)).ExecuteDeleteAsync(ct); // packages cascade
        db.Advisories.AddRange(entities);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        db.ChangeTracker.Clear();
        return changedIds;
    }

    // PostgreSQL timestamptz has microsecond resolution, whereas OSV JSON timestamps can include 100ns ticks.
    private static bool TimestampsEqual(DateTimeOffset a, DateTimeOffset b) =>
        Math.Abs((a.ToUniversalTime() - b.ToUniversalTime()).Ticks) < TimeSpan.TicksPerMicrosecond;

    private static bool NullableTimestampsEqual(DateTimeOffset? a, DateTimeOffset? b) =>
        (a, b) switch
        {
            (null, null) => true,
            ({ } x, { } y) => TimestampsEqual(x, y),
            _ => false,
        };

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
