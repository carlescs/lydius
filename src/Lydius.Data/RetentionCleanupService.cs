using Lydius.Core.Contracts;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

public sealed record RetentionCleanupResult(int DeletedAnalyses, int DeletedDependencySnapshots, int DeletedContentBlobs);

/// <summary>
/// Removes expired historical analyses beyond <see cref="ServerSettings.AnalysisRetentionDays"/> while always keeping
/// each branch's latest analysis, active baselines and the last analyses of open and dismissed issues (dismissed
/// issues are listed from there; ADR 0045), then reclaims unreferenced dependency
/// snapshots and content blobs.
/// </summary>
public sealed class RetentionCleanupService(LydiusDbContext db, TimeProvider time)
{
    public const int DefaultBatchSize = 500;

    public async Task<RetentionCleanupResult> CleanAsync(CancellationToken ct = default)
    {
        var retentionDays = await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => (int?)s.AnalysisRetentionDays)
            .SingleOrDefaultAsync(ct)
            ?? RetentionLimits.DefaultDays;

        var deletedAnalyses = 0;
        if (retentionDays > 0)
        {
            var cutoff = time.GetUtcNow().AddDays(-retentionDays);
            while (true)
            {
                var deleted = await db.Database.ExecuteSqlAsync(
                    $"""
                    WITH victims AS (
                        SELECT a."Id"
                        FROM analyses a
                        WHERE a."CreatedAt" < {cutoff}
                          AND EXISTS (
                              SELECT 1 FROM analyses newer
                              WHERE newer."BranchId" = a."BranchId"
                                AND (newer."CreatedAt" > a."CreatedAt" OR (newer."CreatedAt" = a."CreatedAt" AND newer."Id" > a."Id"))
                          )
                          AND NOT EXISTS (
                              SELECT 1 FROM issues i
                              WHERE i."LastSeenAnalysisId" = a."Id" AND i."Status" IN (0, 2, 3)
                          )
                          AND NOT EXISTS (
                              SELECT 1 FROM analyses child
                              WHERE child."BaselineAnalysisId" = a."Id"
                                AND (
                                    child."CreatedAt" >= {cutoff}
                                    OR NOT EXISTS (
                                        SELECT 1 FROM analyses newer2
                                        WHERE newer2."BranchId" = child."BranchId"
                                          AND (newer2."CreatedAt" > child."CreatedAt" OR (newer2."CreatedAt" = child."CreatedAt" AND newer2."Id" > child."Id"))
                                    )
                                )
                          )
                        ORDER BY a."CreatedAt", a."Id"
                        LIMIT {DefaultBatchSize}
                    )
                    DELETE FROM analyses a
                    USING victims v
                    WHERE a."Id" = v."Id"
                    """,
                    ct);
                deletedAnalyses += deleted;
                if (deleted < DefaultBatchSize)
                {
                    break;
                }
            }
        }

        // Always sweep unreferenced snapshots and content blobs so project/branch deletes also reclaim storage.
        var deletedSnapshots = await db.Database.ExecuteSqlAsync(
            $"""
            DELETE FROM dependency_snapshots s
            WHERE NOT EXISTS (
                SELECT 1 FROM analyses a WHERE a."DependencySnapshotId" = s."Id"
            )
            """,
            ct);

        var deletedBlobs = await db.Database.ExecuteSqlAsync(
            $"""
            DELETE FROM content_blobs b
            WHERE NOT EXISTS (SELECT 1 FROM findings f WHERE f."SnippetHash" = b."Hash")
              AND NOT EXISTS (SELECT 1 FROM findings f WHERE f."DependencyPathsHash" = b."Hash")
              AND NOT EXISTS (SELECT 1 FROM findings f WHERE f."ComplexityHash" = b."Hash")
              AND NOT EXISTS (SELECT 1 FROM fix_snippets x WHERE x."SnippetHash" = b."Hash")
              AND NOT EXISTS (SELECT 1 FROM analyses a WHERE a."CoverageHash" = b."Hash")
            """,
            ct);

        return new RetentionCleanupResult(deletedAnalyses, deletedSnapshots, deletedBlobs);
    }
}
