using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Microsoft.Extensions.Options;

namespace Lydius.Worker.Osv;

/// <summary>Summary of one ecosystem's sync.</summary>
internal sealed record SyncResult(Ecosystem Ecosystem, bool WasFullSync, int AdvisoriesWritten);

/// <summary>
/// Keeps PostgreSQL in step with OSV. The first sync of an ecosystem (or one after a long gap) loads
/// <c>all.zip</c>; later syncs read <c>modified_id.csv</c> and fetch only advisories that changed.
/// </summary>
internal sealed partial class AdvisorySyncService(
    OsvClient osv, AdvisoryStore store, IOptions<AdvisorySyncOptions> options, ILogger<AdvisorySyncService> logger)
{
    private readonly AdvisorySyncOptions options = options.Value;

    public async Task<IReadOnlyList<SyncResult>> SyncAllAsync(CancellationToken ct)
    {
        var results = new List<SyncResult>();
        foreach (var ecosystem in options.Ecosystems.Distinct())
        {
            results.Add(await SyncAsync(ecosystem, ct));
        }

        return results;
    }

    public async Task<SyncResult> SyncAsync(Ecosystem ecosystem, CancellationToken ct)
    {
        var lastModified = await store.GetLastModifiedAsync(ecosystem, ct);
        if (lastModified is { } since)
        {
            var changed = new List<(DateTimeOffset Modified, string Id)>();
            await foreach (var item in osv.GetModifiedSinceAsync(ecosystem, since, ct))
            {
                changed.Add(item);
                if (changed.Count > options.FullSyncThreshold)
                {
                    break;
                }
            }

            if (changed.Count <= options.FullSyncThreshold)
            {
                return await IncrementalSyncAsync(ecosystem, since, changed, ct);
            }
        }

        return await FullSyncAsync(ecosystem, ct);
    }

    private async Task<SyncResult> FullSyncAsync(Ecosystem ecosystem, CancellationToken ct)
    {
        LogFullSyncStarting(logger, ecosystem);
        var batch = new List<OsvAdvisory>(options.BatchSize);
        var newest = DateTimeOffset.MinValue;
        var written = 0;

        await foreach (var advisory in osv.GetAllAsync(ecosystem, ct))
        {
            batch.Add(advisory);
            newest = advisory.Modified > newest ? advisory.Modified : newest;
            if (batch.Count >= options.BatchSize)
            {
                await store.UpsertAsync(batch, ct);
                written += batch.Count;
                batch.Clear();
            }
        }

        await store.UpsertAsync(batch, ct);
        written += batch.Count;

        // Only record progress once everything is stored, so an interrupted sync starts over.
        if (written > 0)
        {
            await store.SaveProgressAsync(ecosystem, newest, ct);
        }

        LogSyncFinished(logger, ecosystem, "full", written);
        return new SyncResult(ecosystem, WasFullSync: true, written);
    }

    private async Task<SyncResult> IncrementalSyncAsync(
        Ecosystem ecosystem, DateTimeOffset since, List<(DateTimeOffset Modified, string Id)> changed, CancellationToken ct)
    {
        if (changed.Count == 0)
        {
            LogSyncFinished(logger, ecosystem, "incremental", 0);
            return new SyncResult(ecosystem, WasFullSync: false, 0);
        }

        var ids = changed.Select(c => c.Id).Distinct(StringComparer.Ordinal).ToList();
        var downloaded = new System.Collections.Concurrent.ConcurrentBag<OsvAdvisory>();
        await Parallel.ForEachAsync(
            ids,
            new ParallelOptions { MaxDegreeOfParallelism = options.MaxParallelDownloads, CancellationToken = ct },
            async (id, token) =>
            {
                if (await osv.GetAsync(ecosystem, id, token) is { } advisory)
                {
                    downloaded.Add(advisory);
                }
            });

        foreach (var chunk in downloaded.Chunk(options.BatchSize))
        {
            await store.UpsertAsync(chunk, ct);
        }

        var newest = changed.Max(c => c.Modified);
        await store.SaveProgressAsync(ecosystem, newest > since ? newest : since, ct);

        LogSyncFinished(logger, ecosystem, "incremental", downloaded.Count);
        return new SyncResult(ecosystem, WasFullSync: false, downloaded.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Downloading all {Ecosystem} advisories from OSV")]
    private static partial void LogFullSyncStarting(ILogger logger, Ecosystem ecosystem);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Ecosystem} advisories synced ({Mode}): {Count} written")]
    private static partial void LogSyncFinished(ILogger logger, Ecosystem ecosystem, string mode, int count);
}
