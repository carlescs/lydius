using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Analyzers.ESLint;
using Lydius.Analyzers.Trivy;
using Lydius.Analyzers.Go;
using Lydius.Analyzers.Java;
using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.Web;
using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Secrets;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Plugins;

namespace Lydius.Cli.Output;

/// <summary>Prints scan results for humans (CI logs).</summary>
internal static class ScanReport
{
    public static void WriteDependencies(TextWriter output, ScaResult result)
    {
        var lockfiles = result.Dependencies.Select(d => d.ManifestPath).Distinct(StringComparer.Ordinal).Count();
        var direct = result.Dependencies.Count(d => d.IsDirect);
        output.WriteLine(
            $"Found {result.Dependencies.Count} dependencies ({direct} direct, {result.Dependencies.Count - direct} transitive) in {lockfiles} lockfile(s).");
    }

    public static void WriteSecretsScan(TextWriter output, SecretsResult result) =>
        output.WriteLine(
            $"Checked {result.FilesScanned} file(s) for secrets"
            + (result.Allowed > 0 ? $" ({result.Allowed} finding(s) allowed by {SecretsAllowlist.FileName} or {SecretsAllowlist.InlineMarker})." : "."));

    public static void WriteCSharpScan(TextWriter output, CSharpResult result)
    {
        if (result.Mode == LoadMode.None)
        {
            return;
        }

        var how = result.Mode == LoadMode.MSBuild
            ? $"{result.ProjectCount} project(s) loaded with MSBuild"
            : "without project information";
        output.WriteLine(
            $"Analyzed {result.FileCount} C# file(s), {how}"
            + (result.Allowed > 0 ? $" ({result.Allowed} finding(s) allowed by {CSharpAnalyzer.AllowMarker})." : "."));

        var compiler = result.Findings.Count(f => RuleCatalog.IsCompilerRule(f.RuleId));
        if (compiler > 0)
        {
            output.WriteLine($"The C# compiler reported {compiler} error(s) and warning(s).");
        }
    }

    public static void WriteTypeScriptScan(TextWriter output, TypeScriptResult result)
    {
        if (result.FileCount == 0 && result.Skipped == 0)
        {
            return;
        }

        var notes = new List<string>();
        if (result.Skipped > 0)
        {
            notes.Add($"{result.Skipped} declaration, minified or generated file(s) skipped");
        }

        if (result.Allowed > 0)
        {
            notes.Add($"{result.Allowed} finding(s) allowed by {TypeScriptAnalyzer.AllowMarker}");
        }

        output.WriteLine($"Analyzed {result.FileCount} TypeScript/JavaScript file(s)" + (notes.Count > 0 ? $" ({string.Join("; ", notes)})." : "."));
    }

    public static void WriteJavaScan(TextWriter output, JavaResult result)
    {
        if (result.FileCount == 0 && result.Skipped == 0)
        {
            return;
        }

        var notes = new List<string>();
        if (result.Skipped > 0)
        {
            notes.Add($"{result.Skipped} generated file(s) skipped");
        }

        if (result.Allowed > 0)
        {
            notes.Add($"{result.Allowed} finding(s) allowed by {JavaAnalyzer.AllowMarker}");
        }

        output.WriteLine($"Analyzed {result.FileCount} Java file(s)" + (notes.Count > 0 ? $" ({string.Join("; ", notes)})." : "."));
    }

    public static void WriteGoScan(TextWriter output, GoResult result)
    {
        if (result.FileCount == 0 && result.Skipped == 0)
        {
            return;
        }

        var notes = new List<string>();
        if (result.Skipped > 0)
        {
            notes.Add($"{result.Skipped} generated file(s) skipped");
        }

        if (result.Allowed > 0)
        {
            notes.Add($"{result.Allowed} finding(s) allowed by {GoAnalyzer.AllowMarker}");
        }

        output.WriteLine($"Analyzed {result.FileCount} Go file(s)" + (notes.Count > 0 ? $" ({string.Join("; ", notes)})." : "."));
    }

    public static void WriteWebScan(TextWriter output, WebResult result)
    {
        if (result.HtmlFileCount == 0 && result.CssFileCount == 0 && result.Skipped == 0)
        {
            return;
        }

        var notes = new List<string>();
        if (result.Skipped > 0)
        {
            notes.Add($"{result.Skipped} minified or generated file(s) skipped");
        }

        if (result.Allowed > 0)
        {
            notes.Add($"{result.Allowed} finding(s) allowed by {WebAnalyzer.AllowMarker}");
        }

        output.WriteLine(
            $"Analyzed {result.HtmlFileCount} HTML and {result.CssFileCount} CSS file(s)" + (notes.Count > 0 ? $" ({string.Join("; ", notes)})." : "."));
    }

    public static void WritePlugins(TextWriter output, TextWriter error, PluginCatalog catalog)
    {
        WriteProblems(error, catalog.Problems.Select(p => $"plugin {p.Path}: {p.Message}"));
        output.WriteLine(catalog.Plugins.Count == 0
            ? "No rule plugins found: only dependencies are checked."
            : $"Rule plugins: {string.Join(", ", catalog.Plugins.Select(p => $"{p.Name} {p.Version} ({p.Rules.Count} rules)"))}");
    }

    /// <summary>What the ESLint reports held (ADR 0064); nothing when the scan read none.</summary>
    public static void WriteESLintScan(TextWriter output, ESLintResult result)
    {
        if (result.Reports.Count == 0)
        {
            return;
        }

        var notes = new List<string>();
        var unmatched = result.Reports.Sum(r => r.Unmatched);
        if (unmatched > 0)
        {
            notes.Add($"{unmatched} file(s) not in this repository or excluded");
        }

        if (result.ParseErrors > 0)
        {
            notes.Add($"{result.ParseErrors} file(s) ESLint could not parse");
        }

        output.WriteLine(
            $"Read {result.Reports.Count} ESLint report(s): {string.Join(", ", result.Reports.Select(r => r.Path))}. "
            + $"{result.Findings.Count} message(s) in {result.Reports.Sum(r => r.Files)} file(s)"
            + (notes.Count > 0 ? $" ({string.Join("; ", notes)})." : "."));
    }

    /// <summary>What the Trivy reports held (ADR 0065); nothing when the scan read none.</summary>
    public static void WriteTrivyScan(TextWriter output, TrivyResult result)
    {
        if (result.Reports.Count == 0)
        {
            return;
        }

        output.WriteLine(
            $"Read {result.Reports.Count} Trivy report(s): {string.Join(", ", result.Reports.Select(r => r.Path))}. "
            + $"{result.Reports.Sum(r => r.Vulnerabilities)} vulnerabilities in {result.Reports.Select(r => r.Artifact).Distinct(StringComparer.Ordinal).Count()} image(s), "
            + $"{result.Findings.Count} advisory finding(s).");
    }

    public static void WriteProblems(TextWriter error, IEnumerable<string> problems)
    {
        foreach (var problem in problems)
        {
            error.WriteLine($"warning: {problem}");
        }
    }

    /// <summary>Findings, new ones first, each marked NEW when the server did not see it in the baseline.</summary>
    public static void WriteFindings(TextWriter output, IReadOnlyList<Finding> findings, IReadOnlySet<string> newFingerprints)
    {
        if (findings.Count == 0)
        {
            output.WriteLine("No findings.");
            return;
        }

        output.WriteLine();
        foreach (var finding in findings
            .OrderByDescending(f => newFingerprints.Contains(f.Fingerprint.Value))
            .ThenByDescending(f => f.Severity)
            .ThenBy(f => f.Location.FilePath, StringComparer.Ordinal))
        {
            var marker = newFingerprints.Contains(finding.Fingerprint.Value) ? "NEW" : string.Empty;
            var location = finding.Location.StartLine is { } line ? $"{finding.Location.FilePath}:{line}" : finding.Location.FilePath;
            output.WriteLine($"  {marker,-3}  {Label(finding.Severity),-8}  {finding.RuleId}  {location}");
            output.WriteLine($"                 {finding.Message}");
            WriteDependencyPaths(output, finding);
            if (finding.HelpUri is not null)
            {
                output.WriteLine($"                 {finding.HelpUri}");
            }

            output.WriteLine();
        }

        var counts = Enum.GetValues<Severity>()
            .OrderDescending()
            .Select(s => (Severity: s, Count: findings.Count(f => f.Severity == s)))
            .Where(x => x.Count > 0)
            .Select(x => $"{x.Count} {x.Severity.ToString().ToLowerInvariant()}");
        output.WriteLine($"{findings.Count} finding(s): {string.Join(", ", counts)}.");
    }

    /// <summary>How many dependency paths a finding shows in the log; the dashboard shows all that were found.</summary>
    internal const int PathsShown = 3;

    private static void WriteDependencyPaths(TextWriter output, Finding finding)
    {
        foreach (var path in finding.DependencyPaths.Take(PathsShown))
        {
            output.WriteLine(path.Count == 1
                ? $"                 via: {path[0]} (direct dependency)"
                : $"                 via: {string.Join(" > ", path)}");
        }

        if (finding.DependencyPaths.Count > PathsShown)
        {
            var more = finding.DependencyPaths.Count - PathsShown;
            output.WriteLine($"                 and {more} more path{(more == 1 ? string.Empty : "s")}");
        }
    }

    public static void WriteResult(TextWriter output, AnalysisUploadResponse result)
    {
        if (result.BaselineAnalysisId is null)
        {
            output.WriteLine($"Analysis uploaded to {result.Project} ({result.Branch}). No baseline yet: this analysis is the baseline.");
        }
        else
        {
            var dismissed = result.DismissedIssues > 0 ? $" ({result.DismissedIssues} dismissed, not counted)." : ".";
            output.WriteLine(
                $"Analysis uploaded to {result.Project} ({result.Branch}). Compared with {result.BaselineBranch} @ {Short(result.BaselineCommitSha)}: "
                + $"{result.NewIssues} new, {result.ExistingIssues} existing, {result.FixedIssues} fixed{dismissed}");
        }

        if (result.Coverage is { } coverage)
        {
            var newCode = coverage.NewCoverableLines switch
            {
                null => string.Empty,
                0 => "; no coverable line changed",
                var lines => $"; new code: {CoverageTotals.Format(coverage.NewLinePercent)} of {lines} line(s)",
            };
            output.WriteLine($"Coverage: {CoverageTotals.Format(coverage.LinePercent)} of {coverage.CoverableLines} line(s){newCode}.");
        }

        output.WriteLine($"Quality gate: {(result.Gate == GateStatus.Passed ? "PASSED" : "FAILED")} - {result.GateReason}");
        if (result.AnalysisUrl is not null)
        {
            output.WriteLine($"Details: {result.AnalysisUrl.AbsoluteUri}");
        }
    }

    public static string Label(Severity severity) => severity.ToString().ToUpperInvariant();

    private static string Short(string? sha) => sha is { Length: > 7 } ? sha[..7] : sha ?? "?";
}
