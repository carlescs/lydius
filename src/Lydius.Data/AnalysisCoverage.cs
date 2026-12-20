using Lydius.Core.Contracts;
using Lydius.Data.Entities;

namespace Lydius.Data;

/// <summary>Moves an analysis's coverage counts between <see cref="CoverageTotals"/> and its columns (ADR 0051).</summary>
public static class AnalysisCoverage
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
}
