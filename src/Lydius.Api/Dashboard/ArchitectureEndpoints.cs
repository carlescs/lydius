using Lydius.Api.Analyses;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Plugins;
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

/// <summary>An analysis's coupling and cohesion metrics for the dashboard (ADR 0068, 0071).</summary>
internal static class ArchitectureEndpoints
{
    private static readonly string[] Languages = ["csharp", "typescript"];

    public static RouteGroupBuilder MapArchitectureEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/analyses/{id:guid}/architecture", GetArchitectureAsync);
        api.MapGet("/analyses/{id:guid}/architecture/graph", GetArchitectureGraphAsync);
        return api;
    }

    private sealed record ArchitectureQuery(
        string? Q,
        string? Language,
        ArchitectureTypeSort? Sort,
        int? Page,
        int? PageSize);

    private static async Task<IResult> GetArchitectureAsync(
        Guid id,
        [AsParameters] ArchitectureQuery query,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        var row = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                Analysis = a,
                a.Branch!.Project!.RuleSettings,
                Content = a.ArchitectureMetricsBlob == null ? null : a.ArchitectureMetricsBlob.Content,
            })
            .SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return Results.NotFound();
        }

        var summary = AnalysisArchitecture.Summary(row.Analysis);
        var limits = LimitsOf(rules, row.RuleSettings);
        if (row.Content is null)
        {
            return Results.Ok(new ArchitectureMetricsResponse(summary, [], [], 0, 1, DashboardEndpoints.DefaultPageSize, [], [], limits));
        }

        var metrics = ArchitectureJson.Deserialize(row.Content);

        IEnumerable<UploadedModuleMetrics> modules = metrics.Modules;
        IEnumerable<UploadedTypeMetrics> types = metrics.Types;
        IEnumerable<UploadedArchitectureEdge> moduleEdges = metrics.ModuleEdges ?? [];
        IEnumerable<UploadedArchitectureEdge> typeEdges = metrics.TypeEdges ?? [];

        if (!string.IsNullOrWhiteSpace(query.Language))
        {
            var lang = query.Language.Trim();
            modules = modules.Where(m => string.Equals(m.Language, lang, StringComparison.OrdinalIgnoreCase));
            types = types.Where(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));
            moduleEdges = moduleEdges.Where(e => string.Equals(e.Language, lang, StringComparison.OrdinalIgnoreCase));
            typeEdges = typeEdges.Where(e => string.Equals(e.Language, lang, StringComparison.OrdinalIgnoreCase));

            // The summary tiles count what the language filter leaves, as the tables and diagrams do.
            modules = modules.ToList();
            types = types.ToList();
            summary = summary is null ? null : ArchitectureMetricsSummary.Of(new UploadedArchitectureMetrics([.. modules], [.. types]));
        }

        var moduleCycles = DependencyCycles.Find(moduleEdges);
        var typeCycles = DependencyCycles.Find(typeEdges);

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            modules = modules.Where(m => m.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            types = types.Where(t =>
                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.Namespace.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.FilePath.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        types = (query.Sort ?? ArchitectureTypeSort.Coupling) switch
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
        var size = Math.Clamp(query.PageSize ?? DashboardEndpoints.DefaultPageSize, 1, DashboardEndpoints.MaxPageSize);
        var number = Math.Max(1, query.Page ?? 1);
        var pagedTypes = typeList.Skip((number - 1) * size).Take(size).ToList();

        return Results.Ok(new ArchitectureMetricsResponse(
            summary,
            moduleList,
            pagedTypes,
            typeList.Count,
            number,
            size,
            moduleCycles,
            typeCycles,
            limits));
    }

    private static async Task<IResult> GetArchitectureGraphAsync(
        Guid id,
        string? language,
        LydiusDbContext db,
        IRuleRegistry rules,
        CancellationToken ct)
    {
        var row = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                Analysis = a,
                a.Branch!.Project!.RuleSettings,
                Content = a.ArchitectureMetricsBlob == null ? null : a.ArchitectureMetricsBlob.Content,
            })
            .SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return Results.NotFound();
        }

        var summary = AnalysisArchitecture.Summary(row.Analysis);
        var limits = LimitsOf(rules, row.RuleSettings);
        if (row.Content is null)
        {
            return Results.Ok(new ArchitectureGraphResponse(summary, [], [], [], [], [], [], limits));
        }

        var metrics = ArchitectureJson.Deserialize(row.Content);
        IEnumerable<UploadedModuleMetrics> modules = metrics.Modules;
        IEnumerable<UploadedTypeMetrics> types = metrics.Types;
        IEnumerable<UploadedArchitectureEdge> moduleEdges = metrics.ModuleEdges ?? [];
        IEnumerable<UploadedArchitectureEdge> typeEdges = metrics.TypeEdges ?? [];

        if (!string.IsNullOrWhiteSpace(language))
        {
            var lang = language.Trim();
            modules = modules.Where(m => string.Equals(m.Language, lang, StringComparison.OrdinalIgnoreCase));
            types = types.Where(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));
            moduleEdges = moduleEdges.Where(e => string.Equals(e.Language, lang, StringComparison.OrdinalIgnoreCase));
            typeEdges = typeEdges.Where(e => string.Equals(e.Language, lang, StringComparison.OrdinalIgnoreCase));
        }

        var moduleEdgeList = moduleEdges.ToList();
        var typeEdgeList = typeEdges.ToList();
        return Results.Ok(new ArchitectureGraphResponse(
            summary,
            modules.ToList(),
            types.ToList(),
            moduleEdgeList,
            typeEdgeList,
            DependencyCycles.Find(moduleEdgeList),
            DependencyCycles.Find(typeEdgeList),
            limits));
    }

    /// <summary>
    /// Each language's <c>high-coupling</c> and <c>low-cohesion</c> maximums: the project's values, else the rules' defaults
    /// (25 and 1 when a plugin is missing).
    /// </summary>
    internal static IReadOnlyList<ArchitectureLimits> LimitsOf(IRuleRegistry rules, RuleSettings? settings) =>
    [
        .. Languages.Select(language => new ArchitectureLimits(
            language,
            Maximum(rules, settings, $"{language}/high-coupling", 25),
            Maximum(rules, settings, $"{language}/low-cohesion", 1))),
    ];

    private static int Maximum(IRuleRegistry rules, RuleSettings? settings, string ruleId, int fallback) =>
        rules.Find(ruleId) is { } rule
            ? new RuleParameters(rule.Parameters, settings?.For(ruleId)).GetInt32("max", fallback)
            : fallback;
}
