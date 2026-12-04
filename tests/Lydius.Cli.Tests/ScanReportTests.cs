using Lydius.Cli.Output;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Cli.Tests;

public sealed class ScanReportTests
{
    [Fact]
    public void Shows_the_first_dependency_paths_and_counts_the_rest()
    {
        var finding = new Finding
        {
            RuleId = "GHSA-test",
            Kind = FindingKind.Sca,
            Severity = Severity.High,
            Message = "v 1.0.0 is affected by GHSA-test.",
            Location = new SourceLocation("package-lock.json"),
            Fingerprint = Fingerprint.Compute("GHSA-test", "package-lock.json", "npm:v", snippet: null),
            DependencyPaths = [.. Enumerable.Range(0, 5).Select(i => (IReadOnlyList<PackageRef>)[new($"root{i}", "2.0.0"), new("v", "1.0.0")])],
        };
        var output = new StringWriter();

        ScanReport.WriteFindings(output, [finding], new HashSet<string>());

        var text = output.ToString();
        Assert.Contains("via: root0@2.0.0 > v@1.0.0", text, StringComparison.Ordinal);
        Assert.Contains("via: root2@2.0.0 > v@1.0.0", text, StringComparison.Ordinal);
        Assert.DoesNotContain("root3", text, StringComparison.Ordinal);
        Assert.Contains("and 2 more paths", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Mentions_dismissed_issues_apart()
    {
        var result = new AnalysisUploadResponse(
            Guid.NewGuid(), "p", "feature", Guid.NewGuid(), "main", "0123456789", GateStatus.Passed, "No new critical or high issues.",
            0, 2, 0, [], AnalysisUrl: null, Summary: string.Empty, DismissedIssues: 1);
        var output = new StringWriter();

        ScanReport.WriteResult(output, result);

        Assert.Contains("Compared with main @ 0123456: 0 new, 2 existing, 0 fixed (1 dismissed, not counted).", output.ToString(), StringComparison.Ordinal);
    }
}
