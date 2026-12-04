using Lydius.Core.Contracts;

namespace Lydius.Cli.Reporting;

/// <summary>The one-line gate result for check runs and commit statuses.</summary>
internal static class StatusText
{
    public static string Of(AnalysisUploadResponse result) => result.BaselineAnalysisId is null
        ? "Baseline established"
        : $"Quality gate {(result.Gate == GateStatus.Passed ? "passed" : "failed")}: {result.NewIssues} new, {result.FixedIssues} fixed";
}
