using System.Globalization;
using Lydius.Cli.Git;
using Lydius.Cli.Server;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Coverage;

namespace Lydius.Cli.Coverage;

/// <summary>
/// The coverage a scan uploads (ADR 0048): the reports <c>--coverage</c> names, or the well-known ones found in the
/// repository, merged by file; with the lines that changed since the baseline the server will compare with, for coverage
/// on new code. Nothing here fails the scan: a problem is a warning, and the scan goes on without (some) coverage.
/// </summary>
internal static class CoverageCollector
{
    /// <param name="patterns">The <c>--coverage</c> values; empty to look for well-known report names.</param>
    public static async Task<UploadedCoverage?> CollectAsync(
        Workspace workspace,
        AnalyzerOptions options,
        IReadOnlyList<string> patterns,
        ILydiusServer lydius,
        string branch,
        MergeRequestRef? mergeRequest,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        IReadOnlyList<string> reports;
        if (patterns.Count > 0)
        {
            reports = CoverageReportFinder.Find(workspace, patterns, out var unmatched);
            foreach (var pattern in unmatched)
            {
                await error.WriteLineAsync($"warning: --coverage {pattern} matched no file.".AsMemory(), ct);
            }
        }
        else
        {
            reports = CoverageReportFinder.Discover(workspace, options);
        }

        if (reports.Count == 0)
        {
            await output.WriteLineAsync((patterns.Count > 0
                ? "No coverage report found."
                : "No coverage report found (pass --coverage to name one).").AsMemory(), ct);
            return null;
        }

        var result = await CoverageReader.ReadAsync(workspace, options, reports, ct);
        foreach (var problem in result.Problems)
        {
            await error.WriteLineAsync($"warning: coverage report {problem}".AsMemory(), ct);
        }

        if (result.Files.Count == 0)
        {
            if (result.Reports.Count > 0)
            {
                await error.WriteLineAsync(
                    "warning: no file in the coverage reports is a file of this repository, so no coverage is uploaded.".AsMemory(), ct);
            }

            return null;
        }

        if (result.Files.Count > UploadedCoverage.MaxFiles || result.CoverableLines > UploadedCoverage.MaxLines)
        {
            await error.WriteLineAsync(
                ($"warning: the coverage reports cover more than {UploadedCoverage.MaxFiles:N0} files or {UploadedCoverage.MaxLines:N0} lines, "
                + "so no coverage is uploaded; narrow them with --exclude.").AsMemory(),
                ct);
            return null;
        }

        await output.WriteLineAsync(Describe(result).AsMemory(), ct);
        var changes = await ChangesAsync(workspace, lydius, branch, mergeRequest, output, error, ct);
        return new UploadedCoverage(
            [.. result.Files.Select(f => new UploadedFileCoverage(
                f.Path,
                [.. f.Lines.Select(l => l.Value.Branches > 0
                    ? new[] { l.Key, l.Value.Hits, l.Value.Branches, l.Value.CoveredBranches }
                    : [l.Key, l.Value.Hits])],
                changes?.Lines.TryGetValue(f.Path, out var changed) == true ? [.. changed.Order()] : null))],
            changes?.Since);
    }

    /// <summary>The lines changed since the baseline's commit; null, with a warning, when that cannot be told.</summary>
    private static async Task<ChangedLines?> ChangesAsync(
        Workspace workspace, ILydiusServer lydius, string branch, MergeRequestRef? mergeRequest, TextWriter output, TextWriter error, CancellationToken ct)
    {
        ProjectBaselineResponse? baseline;
        try
        {
            baseline = await lydius.GetBaselineAsync(branch, mergeRequest?.TargetBranch, ct);
        }
        catch (LydiusServerException ex)
        {
            await error.WriteLineAsync($"warning: coverage on new code is not measured: {ex.Message}".AsMemory(), ct);
            return null;
        }

        if (baseline is null)
        {
            return null; // the first analysis: no code is new
        }

        var (changes, problem) = await ChangedLines.ComputeAsync(workspace.RootPath, baseline.CommitSha, ct);
        if (changes is null)
        {
            await error.WriteLineAsync($"warning: coverage on new code is not measured: {problem}.".AsMemory(), ct);
            return null;
        }

        var shortSha = changes.Since.Length > 7 ? changes.Since[..7] : changes.Since;
        await output.WriteLineAsync(
            string.Create(CultureInfo.InvariantCulture, $"Coverage on new code: lines changed since {shortSha} ({baseline.Branch}) in {changes.Lines.Count} file(s).").AsMemory(),
            ct);
        return changes;
    }

    private static string Describe(CoverageResult result)
    {
        var reports = string.Join(", ", result.Reports.Select(r => $"{r.Path} ({Format(r.Format)})"));
        var unmatched = result.Reports.Sum(r => r.Unmatched);
        var branches = result.Branches > 0
            ? string.Create(CultureInfo.InvariantCulture, $", {CoverageTotals.Format(CoverageTotals.Percent(result.CoveredBranches, result.Branches))} of {result.Branches:N0} branches")
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Read {result.Reports.Count} coverage report(s): {reports}. {CoverageTotals.Format(CoverageTotals.Percent(result.CoveredLines, result.CoverableLines))} of {result.CoverableLines:N0} lines{branches} covered in {result.Files.Count} file(s).")
            + (unmatched > 0 ? string.Create(CultureInfo.InvariantCulture, $" {unmatched} file(s) of the reports are not in this repository (or are excluded).") : string.Empty);
    }

    private static string Format(CoverageFormat format) => format switch
    {
        CoverageFormat.Lcov => "LCOV",
        _ => format.ToString(),
    };
}
