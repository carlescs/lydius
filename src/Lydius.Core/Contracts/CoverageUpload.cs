using System.Globalization;

namespace Lydius.Core.Contracts;

/// <summary>
/// The code coverage of a scan, from the coverage reports the CLI read (Cobertura, LCOV, OpenCover; ADR 0048): every
/// coverable line of every file, and which lines changed since the baseline, for coverage on new code. Only line numbers
/// and counts: no code.
/// </summary>
/// <param name="Files">Files with coverable lines, by path relative to the repository root.</param>
/// <param name="ChangesSince">
/// The commit that <see cref="UploadedFileCoverage.ChangedLines"/> were computed against (the baseline's commit, or
/// where it and the scanned commit meet); null when the CLI could not tell which lines changed, so there is no coverage on new code.
/// </param>
public sealed record UploadedCoverage(IReadOnlyList<UploadedFileCoverage> Files, string? ChangesSince = null)
{
    public const int MaxFiles = 100_000;

    /// <summary>Most coverable lines over all files.</summary>
    public const int MaxLines = 2_000_000;

    public const int MaxPathLength = 1000;
}

/// <param name="Lines">
/// One entry per coverable line, sorted by line: <c>[line, hits]</c>, or <c>[line, hits, branches, coveredBranches]</c>
/// for a line with branches. Arrays rather than objects keep big reports small.
/// </param>
/// <param name="ChangedLines">Lines added or changed since <see cref="UploadedCoverage.ChangesSince"/>; null for none.</param>
public sealed record UploadedFileCoverage(string Path, IReadOnlyList<int[]> Lines, IReadOnlyList<int>? ChangedLines = null);

/// <summary>Coverage counts of an analysis, overall and on new code.</summary>
/// <param name="NewCoverableLines">Coverable lines that changed since the baseline; null when unknown (no baseline, or the CLI could not tell).</param>
public sealed record CoverageTotals(
    int CoverableLines,
    int CoveredLines,
    int Branches,
    int CoveredBranches,
    int? NewCoverableLines = null,
    int? NewCoveredLines = null,
    int? NewBranches = null,
    int? NewCoveredBranches = null)
{
    /// <summary>Line coverage in percent; null when nothing is coverable.</summary>
    public double? LinePercent => Percent(CoveredLines, CoverableLines);

    public double? BranchPercent => Percent(CoveredBranches, Branches);

    public double? NewLinePercent => NewCoverableLines is { } total ? Percent(NewCoveredLines ?? 0, total) : null;

    public double? NewBranchPercent => NewBranches is { } total ? Percent(NewCoveredBranches ?? 0, total) : null;

    public static double? Percent(int covered, int total) => total == 0 ? null : Math.Round(100.0 * covered / total, 1);

    /// <summary>"81.2%", or "–" for nothing to cover.</summary>
    public static string Format(double? percent) =>
        percent is { } p ? p.ToString("0.#", CultureInfo.InvariantCulture) + "%" : "–";

    /// <summary>The counts of an upload; new-code counts only when it knows what changed.</summary>
    public static CoverageTotals Of(UploadedCoverage coverage)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        int lines = 0, covered = 0, branches = 0, coveredBranches = 0;
        int newLines = 0, newCovered = 0, newBranches = 0, newCoveredBranches = 0;
        foreach (var file in coverage.Files)
        {
            var changed = file.ChangedLines is { Count: > 0 } c ? c.ToHashSet() : null;
            foreach (var line in file.Lines)
            {
                var (hit, b, cb) = (line[1] > 0, line.Length >= 4 ? line[2] : 0, line.Length >= 4 ? line[3] : 0);
                lines++;
                covered += hit ? 1 : 0;
                branches += b;
                coveredBranches += cb;
                if (changed?.Contains(line[0]) == true)
                {
                    newLines++;
                    newCovered += hit ? 1 : 0;
                    newBranches += b;
                    newCoveredBranches += cb;
                }
            }
        }

        var known = coverage.ChangesSince is not null;
        return new(
            lines, covered, branches, coveredBranches,
            known ? newLines : null, known ? newCovered : null, known ? newBranches : null, known ? newCoveredBranches : null);
    }
}
