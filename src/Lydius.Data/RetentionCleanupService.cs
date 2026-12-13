using Lydius.Core.Contracts;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

public sealed record RetentionCleanupResult(int DeletedAnalyses, int DeletedDependencySnapshots, int DeletedContentBlobs, int DeletedBranches = 0);

/// <summary>
/// Removes branches that the branch retention rules expire (ADR 0061), with their analyses and issues, then expired historical analyses beyond <see cref="ServerSettings.AnalysisRetentionDays"/> while always keeping
/// each branch's latest analysis, active baselines and the last analyses of open and dismissed issues (dismissed
/// issues are listed from there; ADR 0045), then reclaims unreferenced dependency
/// snapshots and content blobs.
/// </summary>
public sealed class RetentionCleanupService(LydiusDbContext db, TimeProvider time)
{
    public const int DefaultBatchSize = 500;

    public async Task<RetentionCleanupResult> CleanAsync(CancellationToken ct = default)
    {
        var deletedBranches = await RemoveExpiredBranchesAsync(ct);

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
              AND NOT EXISTS (SELECT 1 FROM analyses a WHERE a."ArchitectureMetricsHash" = b."Hash")
            """,
            ct);

        return new RetentionCleanupResult(deletedAnalyses, deletedSnapshots, deletedBlobs, deletedBranches);
    }

    /// <summary>
    /// Deletes every branch whose first matching retention rule (the project's rules, or else the server's) has a
    /// number of days and whose latest analysis (or creation, without one) is older than that. A project's main branch
    /// is never removed. Analyses, findings and issues go with the branch (cascading foreign keys).
    /// </summary>
    private async Task<int> RemoveExpiredBranchesAsync(CancellationToken ct)
    {
        var serverRules = await db.ServerSettings
            .AsNoTracking()
            .Where(s => s.Id == ServerSettings.SingletonId)
            .Select(s => s.BranchRetentionRules)
            .SingleOrDefaultAsync(ct)
            ?? [];

        var projectRules = (await db.Projects
                .AsNoTracking()
                .Select(p => new { p.Id, p.MainBranch, p.BranchRetentionRules })
                .ToListAsync(ct))
            .Select(p => (p.Id, p.MainBranch, Rules: p.BranchRetentionRules ?? serverRules))
            .Where(p => p.Rules.Any(rule => rule.Days > 0))
            .ToDictionary(p => p.Id);
        if (projectRules.Count == 0)
        {
            return 0;
        }

        var projectIds = projectRules.Keys.ToList();
        var branches = await db.Branches
            .AsNoTracking()
            .Where(b => !b.IsMain && projectIds.Contains(b.ProjectId))
            .Select(b => new
            {
                b.Id,
                b.ProjectId,
                b.Name,
                LastActivity = db.Analyses.Where(a => a.BranchId == b.Id).Max(a => (DateTimeOffset?)a.CreatedAt) ?? b.CreatedAt,
            })
            .ToListAsync(ct);

        var now = time.GetUtcNow();
        var expired = branches
            .Select(b =>
            {
                var project = projectRules[b.ProjectId];
                var rule = string.Equals(b.Name, project.MainBranch, StringComparison.Ordinal)
                    ? null
                    : BranchRetention.FirstMatch(project.Rules, b.Name);
                return (b.Id, b.LastActivity, Days: rule?.Days ?? 0);
            })
            .Where(b => b.Days > 0 && b.LastActivity < now.AddDays(-b.Days));

        var deleted = 0;
        foreach (var group in expired.GroupBy(b => b.Days))
        {
            // Check the cutoff again in the delete, so a branch analyzed since it was read stays.
            var cutoff = now.AddDays(-group.Key);
            foreach (var chunk in group.Select(b => b.Id).Chunk(DefaultBatchSize))
            {
                deleted += await db.Branches
                    .Where(b => chunk.Contains(b.Id) && !b.IsMain)
                    .Where(b => !db.Analyses.Any(a => a.BranchId == b.Id && a.CreatedAt >= cutoff))
                    .ExecuteDeleteAsync(ct);
            }
        }

        return deleted;
    }
}
