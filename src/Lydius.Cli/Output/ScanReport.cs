using Lydius.Analyzers.Sca;
using Lydius.Core.Findings;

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

    public static void WriteProblems(TextWriter error, IEnumerable<string> problems)
    {
        foreach (var problem in problems)
        {
            error.WriteLine($"warning: {problem}");
        }
    }

    public static void WriteFindings(TextWriter output, IReadOnlyList<Finding> findings)
    {
        if (findings.Count == 0)
        {
            output.WriteLine("No vulnerable dependencies found.");
            return;
        }

        output.WriteLine();
        foreach (var finding in findings.OrderByDescending(f => f.Severity).ThenBy(f => f.Location.FilePath, StringComparer.Ordinal))
        {
            output.WriteLine($"  {Label(finding.Severity),-8}  {finding.RuleId}  {finding.Location.FilePath}");
            output.WriteLine($"            {finding.Message}");
            if (finding.HelpUri is not null)
            {
                output.WriteLine($"            {finding.HelpUri}");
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

    public static string Label(Severity severity) => severity.ToString().ToUpperInvariant();
}
