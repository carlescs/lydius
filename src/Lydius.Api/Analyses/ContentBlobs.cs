using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>Content-addressed snippets and payloads shared across analyses (ADR 0037).</summary>
internal static class ContentBlobs
{
    /// <summary>Inserts the blobs that are missing, and locks the existing ones until the transaction ends.</summary>
    public static async Task EnsureAsync(LydiusDbContext db, Dictionary<string, string> blobsByHash, CancellationToken ct)
    {
        if (blobsByHash.Count == 0)
        {
            return;
        }

        var hashes = blobsByHash.Keys.ToArray();
        var existing = (await db.Database
                .SqlQuery<string>($"SELECT \"Hash\" AS \"Value\" FROM content_blobs WHERE \"Hash\" = ANY ({hashes}) FOR KEY SHARE")
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        var missing = blobsByHash.Where(kv => !existing.Contains(kv.Key)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var missingHashes = missing.Select(kv => kv.Key).ToArray();
        var missingContents = missing.Select(kv => kv.Value).ToArray();
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO content_blobs ("Hash", "Content")
            SELECT h, c
            FROM unnest({missingHashes}, {missingContents}) AS t(h, c)
            ON CONFLICT ("Hash") DO NOTHING
            """,
            ct);
    }
}
