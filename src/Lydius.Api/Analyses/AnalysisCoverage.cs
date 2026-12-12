using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Data.Entities;

namespace Lydius.Api.Analyses;

/// <summary>Moves an analysis's coverage counts between <see cref="CoverageTotals"/> and its columns (ADR 0051).</summary>
internal static class AnalysisCoverage
{
    public static void Store(Analysis analysis, CoverageTotals? totals)
    {
        analysis.CoverableLines = totals?.CoverableLines;
        analysis.CoveredLines = totals?.CoveredLines;
        analysis.CoverableBranches = totals?.Branches;
        analysis.CoveredBranches = totals?.CoveredBranches;
        analysis.NewCoverableLines = totals?.NewCoverableLines;
        analysis.NewCoveredLines = totals?.NewCoveredLines;
        analysis.NewCoverableBranches = totals?.NewBranches;
        analysis.NewCoveredBranches = totals?.NewCoveredBranches;
    }

    public static CoverageTotals? Totals(Analysis analysis) => analysis.CoverableLines is { } lines
        ? new CoverageTotals(
            lines,
            analysis.CoveredLines ?? 0,
            analysis.CoverableBranches ?? 0,
            analysis.CoveredBranches ?? 0,
            analysis.NewCoverableLines,
            analysis.NewCoveredLines,
            analysis.NewCoverableBranches,
            analysis.NewCoveredBranches)
        : null;

    /// <summary>The coverage an upload keeps: coverage on new code needs a baseline to be new against (ADR 0051).</summary>
    public static UploadedCoverage? Against(UploadedCoverage? uploaded, bool hasBaseline) =>
        uploaded is not null && !hasBaseline ? uploaded with { ChangesSince = null } : uploaded;

    /// <summary>
    /// The coverage of the files no pattern leaves out: the project's analysis and coverage exclusions (ADR 0060), also
    /// for an older CLI that does not apply them. Null when no file is left.
    /// </summary>
    public static UploadedCoverage? Without(UploadedCoverage? uploaded, PathExclusions excluded)
    {
        if (uploaded is null || excluded.IsEmpty)
        {
            return uploaded;
        }

        var files = uploaded.Files.Where(f => !excluded.IsExcluded(f.Path)).ToList();
        return files.Count == 0 ? null : uploaded with { Files = files };
    }

    public static CoverageTotals? TotalsOf(UploadedCoverage? coverage) => coverage is null ? null : CoverageTotals.Of(coverage);

    /// <summary>The files whose changed coverable lines are not covered, most such lines first.</summary>
    public static IReadOnlyList<UncoveredNewCode> UncoveredNewCode(UploadedCoverage? coverage)
    {
        if (coverage?.ChangesSince is null)
        {
            return [];
        }

        return [.. coverage.Files
            .Select(f =>
            {
                var changed = f.ChangedLines?.ToHashSet() ?? [];
                var uncovered = f.Lines.Where(l => l[1] == 0 && changed.Contains(l[0])).Select(l => l[0]).ToList();
                return (f.Path, Uncovered: uncovered);
            })
            .Where(f => f.Uncovered.Count > 0)
            .OrderByDescending(f => f.Uncovered.Count).ThenBy(f => f.Path, StringComparer.Ordinal)
            .Select(f => new UncoveredNewCode(f.Path, f.Uncovered.Count, LineRanges.Format(f.Uncovered)))];
    }
}
