using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>How the coverage tab sorts files.</summary>
internal enum CoverageSort
{
    /// <summary>Most uncovered lines first.</summary>
    Uncovered,

    /// <summary>Lowest line coverage first.</summary>
    Coverage,

    /// <summary>Most uncovered changed lines first.</summary>
    New,

    Path,
}

/// <summary>An analysis's coverage for the dashboard: totals, its files, and one file's lines (ADR 0051).</summary>
internal static class CoverageEndpoints
{
    public static RouteGroupBuilder MapCoverageEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/analyses/{id:guid}/coverage", ListFilesAsync);
        api.MapGet("/analyses/{id:guid}/coverage/file", GetFileAsync);
        return api;
    }

    /// <summary>Query string of the file list: <c>?path=src&amp;newOnly=true&amp;sort=Coverage&amp;page=2&amp;pageSize=50</c>.</summary>
    private sealed record CoverageFilter(string? Path, bool? NewOnly, CoverageSort? Sort, int? Page, int? PageSize);

    private static async Task<IResult> ListFilesAsync(Guid id, [AsParameters] CoverageFilter filter, LydiusDbContext db, CancellationToken ct)
    {
        var (path, newOnly, sort, page, pageSize) = filter;
        if (await LoadAsync(db, id, ct) is not var (totals, files))
        {
            return Results.NotFound();
        }

        var size = Math.Clamp(pageSize ?? DashboardEndpoints.DefaultPageSize, 1, DashboardEndpoints.MaxPageSize);
        var number = Math.Max(1, page ?? 1);
        IEnumerable<CoverageFileItem> items = files.Select(Item);
        if (!string.IsNullOrWhiteSpace(path))
        {
            var term = path.Trim();
            items = items.Where(f => f.Path.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (newOnly == true)
        {
            items = items.Where(f => f.NewCoverableLines > 0);
        }

        items = (sort ?? CoverageSort.Uncovered) switch
        {
            CoverageSort.Coverage => items.OrderBy(f => f.LinePercent ?? 100).ThenByDescending(f => f.CoverableLines - f.CoveredLines),
            CoverageSort.New => items.OrderByDescending(f => f.NewCoverableLines - f.NewCoveredLines).ThenBy(f => f.NewLinePercent ?? 100),
            CoverageSort.Path => items,
            _ => items.OrderByDescending(f => f.CoverableLines - f.CoveredLines).ThenBy(f => f.LinePercent ?? 100),
        };
        var list = items.ThenByPath().ToList();

        return Results.Ok(new CoverageFilesPage(
            totals,
            totals?.NewCoverableLines is not null,
            [.. list.Skip((number - 1) * size).Take(size)],
            list.Count,
            number,
            size));
    }

    private static async Task<IResult> GetFileAsync(Guid id, string? path, LydiusDbContext db, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(path) || await LoadAsync(db, id, ct) is not var (_, files)
            || files.FirstOrDefault(f => string.Equals(f.Path, path, StringComparison.Ordinal)) is not { } file)
        {
            return Results.NotFound();
        }

        return Results.Ok(new CoverageFileDetail(
            Item(file),
            file.Lines,
            file.Changed ?? [],
            LineRanges.Format(file.Lines.Where(l => l[1] == 0).Select(l => l[0]))));
    }

    /// <summary>The analysis's totals and stored files; null when there is no such analysis.</summary>
    private static async Task<(CoverageTotals? Totals, IReadOnlyList<StoredFileCoverage> Files)?> LoadAsync(
        LydiusDbContext db, Guid id, CancellationToken ct)
    {
        var analysis = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new { Analysis = a, Content = a.CoverageBlob == null ? null : a.CoverageBlob.Content })
            .SingleOrDefaultAsync(ct);
        if (analysis is null)
        {
            return null;
        }

        return (AnalysisCoverage.Totals(analysis.Analysis), analysis.Content is null ? [] : CoverageJson.Deserialize(analysis.Content));
    }

    private static CoverageFileItem Item(StoredFileCoverage file) => new(
        file.Path,
        file.CoverableLines,
        file.CoveredLines,
        file.Branches,
        file.CoveredBranches,
        file.NewCoverableLines,
        file.NewCoveredLines);

    private static IOrderedEnumerable<CoverageFileItem> ThenByPath(this IEnumerable<CoverageFileItem> items) =>
        items is IOrderedEnumerable<CoverageFileItem> ordered
            ? ordered.ThenBy(f => f.Path, StringComparer.Ordinal)
            : items.OrderBy(f => f.Path, StringComparer.Ordinal);
}
