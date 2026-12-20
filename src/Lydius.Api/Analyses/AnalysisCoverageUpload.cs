using Lydius.Core.Analysis;
using Lydius.Core.Contracts;

namespace Lydius.Api.Analyses;

/// <summary>Helpers for filtering and summarizing uploaded coverage reports (ADR 0051, 0060).</summary>
internal static class AnalysisCoverageUpload
{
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
