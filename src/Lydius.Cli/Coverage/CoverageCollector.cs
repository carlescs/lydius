using System.Globalization;
using Lydius.Cli.Git;
using Lydius.Cli.Server;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Coverage;

namespace Lydius.Cli.Coverage;

/// <summary>
/// The coverage a scan uploads (ADR 0051): the reports <c>--coverage</c> names, or the well-known ones found in the
/// repository, merged by file; with the lines that changed since the baseline the server will compare with, for coverage
/// on new code. Nothing here fails the scan: a problem is a warning, and the scan goes on without (some) coverage.
/// </summary>
internal static class CoverageCollector
{
    public static async Task<UploadedCoverage?> CollectAsync(
        CoverageRequest request, ILydiusServer lydius, TextWriter output, TextWriter error, CancellationToken ct)
    {
        var (workspace, options, coverageOptions, patterns, branch, mergeRequest) = request;
        var reports = await FindReportsAsync(workspace, coverageOptions.ReportSearch, patterns, output, error, ct);
        if (reports.Count == 0)
        {
            return null;
        }

        var result = Without(await CoverageReader.ReadAsync(workspace, options, reports, ct), coverageOptions.Excluded, out var excludedFiles);
        if (excludedFiles > 0)
        {
            await output.WriteLineAsync(
                string.Create(CultureInfo.InvariantCulture, $"Left {excludedFiles} file(s) out of coverage (the project's coverage exclusions).").AsMemory(), ct);
        }

        foreach (var problem in result.Problems)
        {
            await error.WriteLineAsync($"warning: coverage report {problem}".AsMemory(), ct);
        }

        if (await IsUnusableAsync(result, error, ct))
        {
            return null;
        }

        await output.WriteLineAsync(Describe(result).AsMemory(), ct);
        var changes = await ChangesAsync(workspace, lydius, branch, mergeRequest, output, error, ct);
        return new UploadedCoverage([.. result.Files.Select(f => ToUpload(f, changes))], changes?.Since);
    }

    /// <summary>The coverage of the files <paramref name="excluded"/> leaves in, with its totals counted again.</summary>
    internal static CoverageResult Without(CoverageResult result, PathExclusions excluded, out int excludedFiles)
    {
        excludedFiles = 0;
        if (excluded.IsEmpty)
        {
            return result;
        }

        var kept = result.Files.Where(f => !excluded.IsExcluded(f.Path)).ToList();
        excludedFiles = result.Files.Count - kept.Count;
        return excludedFiles == 0 ? result : new CoverageResult(kept, result.Reports, result.Problems);
    }

    /// <summary>The reports <c>--coverage</c> names, or the well-known ones; says so when there is none.</summary>
    private static async Task<IReadOnlyList<string>> FindReportsAsync(
        Workspace workspace, AnalyzerOptions options, IReadOnlyList<string> patterns, TextWriter output, TextWriter error, CancellationToken ct)
    {
        if (patterns.Count == 0)
        {
            var found = CoverageReportFinder.Discover(workspace, options);
            if (found.Count == 0)
            {
                await output.WriteLineAsync("No coverage report found (pass --coverage to name one).".AsMemory(), ct);
            }

            return found;
        }

        var reports = CoverageReportFinder.Find(workspace, patterns, out var unmatched);
        foreach (var pattern in unmatched)
        {
            await error.WriteLineAsync($"warning: --coverage {pattern} matched no file.".AsMemory(), ct);
        }

        if (reports.Count == 0)
        {
            await output.WriteLineAsync("No coverage report found.".AsMemory(), ct);
        }

        return reports;
    }

    /// <summary>True, with a warning, when the reports cover no file of the repository or too much to upload.</summary>
    private static async Task<bool> IsUnusableAsync(CoverageResult result, TextWriter error, CancellationToken ct)
    {
        if (result.Files.Count == 0)
        {
            if (result.Reports.Count > 0)
            {
                await error.WriteLineAsync(
                    "warning: no file in the coverage reports is a file of this repository that is not excluded, so no coverage is uploaded.".AsMemory(), ct);
            }

            return true;
        }

        if (result.Files.Count > UploadedCoverage.MaxFiles || result.CoverableLines > UploadedCoverage.MaxLines)
        {
            await error.WriteLineAsync(
                ($"warning: the coverage reports cover more than {UploadedCoverage.MaxFiles:N0} files or {UploadedCoverage.MaxLines:N0} lines, "
                + "so no coverage is uploaded; narrow them with --exclude.").AsMemory(),
                ct);
            return true;
        }

        return false;
    }

    private static UploadedFileCoverage ToUpload(FileCoverage file, ChangedLines? changes) => new(
        file.Path,
        [.. file.Lines.Select(l => l.Value.Branches > 0
            ? new[] { l.Key, l.Value.Hits, l.Value.Branches, l.Value.CoveredBranches }
            : [l.Key, l.Value.Hits])],
        changes?.Lines.TryGetValue(file.Path, out var changed) == true ? [.. changed.Order()] : null);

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

/// <summary>What a scan collects coverage for.</summary>
/// <param name="Options">The analysis's options: files they leave out have no coverage.</param>
/// <param name="CoverageOptions">What the report search skips, and the paths left out of coverage only (ADR 0060).</param>
/// <param name="Patterns">The <c>--coverage</c> values; empty to look for well-known report names.</param>
internal sealed record CoverageRequest(
    Workspace Workspace,
    AnalyzerOptions Options,
    CoverageOptions CoverageOptions,
    IReadOnlyList<string> Patterns,
    string Branch,
    MergeRequestRef? MergeRequest);

/// <summary>Coverage settings of a scan beside the analysis's options (ADR 0060).</summary>
/// <param name="ReportSearch">What the search for well-known reports skips: <c>--exclude</c>, not the project's exclusions.</param>
/// <param name="Excluded">The project's coverage exclusions: files whose coverage is left out.</param>
internal sealed record CoverageOptions(AnalyzerOptions ReportSearch, PathExclusions Excluded);
