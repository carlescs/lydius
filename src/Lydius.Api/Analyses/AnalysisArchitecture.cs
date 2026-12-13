using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Data.Entities;

namespace Lydius.Api.Analyses;

/// <summary>
/// Moves an analysis's architecture metrics between <see cref="ArchitectureMetricsSummary"/> and its columns,
/// and applies project exclusions on upload.
/// </summary>
internal static class AnalysisArchitecture
{
    public static void Store(Analysis analysis, ArchitectureMetricsSummary? summary)
    {
        analysis.ArchitectureModuleCount = summary?.ModuleCount;
        analysis.ArchitectureTypeCount = summary?.TypeCount;
        analysis.ArchitectureAvgInstability = summary?.AverageInstability;
        analysis.ArchitectureAvgDistance = summary?.AverageDistance;
        analysis.ArchitectureMaxDistance = summary?.MaxDistance;
        analysis.ArchitectureMaxCoupling = summary?.MaxCoupling;
        analysis.ArchitectureMaxLcom4 = summary?.MaxLcom4;
        analysis.ArchitectureLowCohesionTypes = summary?.LowCohesionTypes;
    }

    public static ArchitectureMetricsSummary? Summary(Analysis analysis) =>
        analysis.ArchitectureModuleCount is { } modules
            ? new ArchitectureMetricsSummary(
                modules,
                analysis.ArchitectureTypeCount ?? 0,
                analysis.ArchitectureAvgInstability ?? 0.0,
                analysis.ArchitectureAvgDistance ?? 0.0,
                analysis.ArchitectureMaxDistance ?? 0.0,
                analysis.ArchitectureMaxCoupling ?? 0,
                analysis.ArchitectureMaxLcom4 ?? 0,
                analysis.ArchitectureLowCohesionTypes ?? 0)
            : null;

    /// <summary>Drops types whose file path is excluded by the project's analysis exclusions.</summary>
    public static UploadedArchitectureMetrics? Without(UploadedArchitectureMetrics? uploaded, PathExclusions excluded)
    {
        if (uploaded is null || uploaded.IsEmpty)
        {
            return null;
        }

        if (excluded.IsEmpty)
        {
            return uploaded;
        }

        var types = uploaded.Types.Where(t => !excluded.IsExcluded(t.FilePath)).ToList();
        if (uploaded.Modules.Count == 0 && types.Count == 0)
        {
            return null;
        }

        var keptTypeIds = types.Select(t => $"{t.Namespace}::{t.Name}").ToHashSet(StringComparer.Ordinal);
        var typeEdges = uploaded.TypeEdges?
            .Where(e => keptTypeIds.Contains(e.Source) && keptTypeIds.Contains(e.Target))
            .ToList();

        return new UploadedArchitectureMetrics(uploaded.Modules, types, uploaded.ModuleEdges, typeEdges);
    }

    public static ArchitectureMetricsSummary? SummaryOf(UploadedArchitectureMetrics? metrics) =>
        metrics is null || metrics.IsEmpty ? null : ArchitectureMetricsSummary.Of(metrics);
}
