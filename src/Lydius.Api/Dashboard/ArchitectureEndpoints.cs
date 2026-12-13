using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

internal enum ArchitectureTypeSort
{
    Coupling,
    Afferent,
    Instability,
    Cohesion,
    Name,
}

/// <summary>An analysis's coupling and cohesion metrics for the dashboard.</summary>
internal static class ArchitectureEndpoints
{
    public static RouteGroupBuilder MapArchitectureEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/analyses/{id:guid}/architecture", GetArchitectureAsync);
        return api;
    }

    private static async Task<IResult> GetArchitectureAsync(
        Guid id,
        string? q,
        string? language,
        ArchitectureTypeSort? sort,
        int? page,
        int? pageSize,
        LydiusDbContext db,
        CancellationToken ct)
    {
        var row = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                Analysis = a,
                Content = a.ArchitectureMetricsBlob == null ? null : a.ArchitectureMetricsBlob.Content,
            })
            .SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return Results.NotFound();
        }

        var summary = AnalysisArchitecture.Summary(row.Analysis);
        if (row.Content is null)
        {
            return Results.Ok(new ArchitectureMetricsResponse(summary, [], [], 0, 1, DashboardEndpoints.DefaultPageSize));
        }

        var metrics = ArchitectureJson.Deserialize(row.Content);

        IEnumerable<UploadedModuleMetrics> modules = metrics.Modules;
        IEnumerable<UploadedTypeMetrics> types = metrics.Types;

        if (!string.IsNullOrWhiteSpace(language))
        {
            var lang = language.Trim();
            modules = modules.Where(m => string.Equals(m.Language, lang, StringComparison.OrdinalIgnoreCase));
            types = types.Where(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            modules = modules.Where(m => m.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            types = types.Where(t =>
                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.Namespace.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.FilePath.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        types = (sort ?? ArchitectureTypeSort.Coupling) switch
        {
            ArchitectureTypeSort.Afferent => types.OrderByDescending(t => t.AfferentCoupling).ThenBy(t => t.Name, StringComparer.Ordinal),
            ArchitectureTypeSort.Instability => types.OrderByDescending(t => t.Instability).ThenByDescending(t => t.EfferentCoupling).ThenBy(t => t.Name, StringComparer.Ordinal),
            ArchitectureTypeSort.Cohesion => types.OrderByDescending(t => t.Lcom4).ThenByDescending(t => t.MethodCount).ThenBy(t => t.Name, StringComparer.Ordinal),
            ArchitectureTypeSort.Name => types.OrderBy(t => t.Name, StringComparer.Ordinal).ThenBy(t => t.FilePath, StringComparer.Ordinal),
            _ => types.OrderByDescending(t => t.EfferentCoupling).ThenByDescending(t => t.Lcom4).ThenBy(t => t.Name, StringComparer.Ordinal),
        };

        var moduleList = modules
            .OrderByDescending(m => m.Distance)
            .ThenByDescending(m => m.EfferentCoupling)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();

        var typeList = types.ToList();
        var size = Math.Clamp(pageSize ?? DashboardEndpoints.DefaultPageSize, 1, DashboardEndpoints.MaxPageSize);
        var number = Math.Max(1, page ?? 1);
        var pagedTypes = typeList.Skip((number - 1) * size).Take(size).ToList();

        return Results.Ok(new ArchitectureMetricsResponse(
            summary,
            moduleList,
            pagedTypes,
            typeList.Count,
            number,
            size));
    }
}
