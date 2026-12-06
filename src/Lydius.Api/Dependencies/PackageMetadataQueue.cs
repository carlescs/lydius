using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace Lydius.Api.Dependencies;

/// <summary>
/// Deduplicated in-memory queue of package versions whose descriptions should be fetched from registries
/// and cached in PostgreSQL in the background.
/// </summary>
internal sealed class PackageMetadataQueue(IOptions<PackageMetadataOptions> options)
{
    private const int BatchSize = 32;

    private readonly Channel<PackageKey> channel = Channel.CreateBounded<PackageKey>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    private readonly ConcurrentDictionary<PackageKey, byte> pending = new();

    public bool IsEnabled => options.Value.Enabled;

    public void EnqueueRange(IEnumerable<PackageKey> keys)
    {
        if (!IsEnabled)
        {
            return;
        }

        foreach (var key in keys)
        {
            if (pending.TryAdd(key, 0) && !channel.Writer.TryWrite(key))
            {
                pending.TryRemove(key, out _);
            }
        }
    }

    public async IAsyncEnumerable<IReadOnlyList<PackageKey>> ReadBatchesAsync(
        [EnumeratorCancellation] CancellationToken ct)
    {
        while (await channel.Reader.WaitToReadAsync(ct))
        {
            var batch = new List<PackageKey>(BatchSize);
            while (batch.Count < BatchSize && channel.Reader.TryRead(out var key))
            {
                batch.Add(key);
            }

            if (batch.Count > 0)
            {
                yield return batch;
            }
        }
    }

    public void MarkDone(IEnumerable<PackageKey> keys)
    {
        foreach (var key in keys)
        {
            pending.TryRemove(key, out _);
        }
    }
}

/// <summary>Fetches queued package descriptions in batches without blocking uploads or dashboard reads.</summary>
internal sealed partial class PackageMetadataWorker(
    PackageMetadataQueue queue,
    IServiceScopeFactory scopes,
    ILogger<PackageMetadataWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var batch in queue.ReadBatchesAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider
                    .GetRequiredService<PackageMetadataService>()
                    .FetchAndCacheBatchAsync(batch, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                LogFailed(logger, ex, batch.Count);
            }
            finally
            {
                queue.MarkDone(batch);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Package metadata fetch failed for a batch of {Count} packages.")]
    private static partial void LogFailed(ILogger logger, Exception exception, int count);
}
