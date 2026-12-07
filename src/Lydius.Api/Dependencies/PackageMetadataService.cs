using System.Collections.Concurrent;
using Lydius.Core.Dependencies;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Lydius.Api.Dependencies;

internal readonly record struct PackageKey(Ecosystem Ecosystem, string Name, string Version)
{
    public static PackageKey? TryNormalize(Ecosystem ecosystem, string name, string version)
    {
        var normalizedName = ecosystem.NormalizePackageName(name);
        var normalizedVersion = version.Trim().ToLowerInvariant();
        if (normalizedName.Length is 0 or > 300 || normalizedVersion.Length is 0 or > 200)
        {
            return null;
        }

        return new PackageKey(ecosystem, normalizedName, normalizedVersion);
    }
}

internal sealed record CachedPackageMetadata(
    IReadOnlyDictionary<PackageKey, string?> Descriptions,
    IReadOnlyList<PackageKey> Missing);

/// <summary>
/// Reads cached package descriptions from PostgreSQL and populates missing entries from public registries.
/// </summary>
internal sealed partial class PackageMetadataService(
    LydiusDbContext db,
    PackageRegistryClient registry,
    IOptions<PackageMetadataOptions> options,
    TimeProvider time,
    ILogger<PackageMetadataService> logger)
{
    public async Task<CachedPackageMetadata> GetCachedAsync(
        IEnumerable<(Ecosystem Ecosystem, string Name, string Version)> dependencies,
        CancellationToken ct)
    {
        var keys = dependencies
            .Select(d => PackageKey.TryNormalize(d.Ecosystem, d.Name, d.Version))
            .OfType<PackageKey>()
            .Distinct()
            .ToList();

        if (keys.Count == 0)
        {
            return new CachedPackageMetadata(new Dictionary<PackageKey, string?>(), []);
        }

        var existing = await LoadRowsAsync(keys, asNoTracking: true, ct);
        var now = time.GetUtcNow();
        var descriptions = new Dictionary<PackageKey, string?>(keys.Count);
        var missing = new List<PackageKey>();

        foreach (var key in keys)
        {
            if (existing.TryGetValue(key, out var row))
            {
                if (!string.IsNullOrEmpty(row.Description))
                {
                    descriptions[key] = row.Description;
                }

                if (row.RetryAt is { } retryAt && retryAt <= now)
                {
                    missing.Add(key);
                }
            }
            else
            {
                missing.Add(key);
            }
        }

        return new CachedPackageMetadata(descriptions, missing);
    }

    public async Task<int> FetchAndCacheBatchAsync(IReadOnlyList<PackageKey> batch, CancellationToken ct)
    {
        var distinct = batch.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return 0;
        }

        var existing = await LoadRowsAsync(distinct, asNoTracking: false, ct);
        var now = time.GetUtcNow();
        var due = distinct
            .Where(k => !existing.TryGetValue(k, out var row) || (row.RetryAt is { } retryAt && retryAt <= now))
            .ToList();

        if (due.Count == 0)
        {
            return 0;
        }

        var maxParallel = Math.Max(1, options.Value.MaxParallelFetches);
        var fetched = new ConcurrentBag<(PackageKey Key, PackageLookupResult Result)>();
        await Parallel.ForEachAsync(
            due,
            new ParallelOptions { MaxDegreeOfParallelism = maxParallel, CancellationToken = ct },
            async (key, token) =>
            {
                var result = await registry.FetchDescriptionAsync(key.Ecosystem, key.Name, key.Version, token);
                fetched.Add((key, result));
            });

        var retryAtTime = now + options.Value.RetryDelay;
        foreach (var (key, result) in fetched)
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Description = result.Description ?? row.Description;
                row.FetchedAt = now;
                row.RetryAt = result.Retryable ? retryAtTime : null;
            }
            else
            {
                db.PackageMetadata.Add(new PackageMetadata
                {
                    Ecosystem = key.Ecosystem,
                    Name = key.Name,
                    Version = key.Version,
                    Description = result.Description,
                    FetchedAt = now,
                    RetryAt = result.Retryable ? retryAtTime : null,
                });
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another replica populated some of the same keys concurrently; drop this batch cleanly.
            LogConcurrentWrite(logger, ex.Message);
            db.ChangeTracker.Clear();
            return 0;
        }

        db.ChangeTracker.Clear();
        return fetched.Count;
    }

    private async Task<Dictionary<PackageKey, PackageMetadata>> LoadRowsAsync(
        IReadOnlyList<PackageKey> keys,
        bool asNoTracking,
        CancellationToken ct)
    {
        var npmNames = keys.Where(k => k.Ecosystem == Ecosystem.Npm).Select(k => k.Name).Distinct(StringComparer.Ordinal).ToArray();
        var nugetNames = keys.Where(k => k.Ecosystem == Ecosystem.NuGet).Select(k => k.Name).Distinct(StringComparer.Ordinal).ToArray();

        IQueryable<PackageMetadata> query = db.PackageMetadata;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (npmNames.Length > 0 && nugetNames.Length > 0)
        {
            query = query.Where(m =>
                (m.Ecosystem == Ecosystem.Npm && npmNames.Contains(m.Name))
                || (m.Ecosystem == Ecosystem.NuGet && nugetNames.Contains(m.Name)));
        }
        else if (npmNames.Length > 0)
        {
            query = query.Where(m => m.Ecosystem == Ecosystem.Npm && npmNames.Contains(m.Name));
        }
        else if (nugetNames.Length > 0)
        {
            query = query.Where(m => m.Ecosystem == Ecosystem.NuGet && nugetNames.Contains(m.Name));
        }
        else
        {
            return [];
        }

        var rows = await query.ToListAsync(ct);
        var keySet = keys.ToHashSet();
        var map = new Dictionary<PackageKey, PackageMetadata>(rows.Count);
        foreach (var row in rows)
        {
            var key = new PackageKey(row.Ecosystem, row.Name, row.Version);
            if (keySet.Contains(key))
            {
                map[key] = row;
            }
        }

        return map;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Concurrent package metadata write ignored: {Error}")]
    private static partial void LogConcurrentWrite(ILogger logger, string error);
}
