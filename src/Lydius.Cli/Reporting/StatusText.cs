using Lydius.Core.Contracts;

namespace Lydius.Cli.Reporting;

/// <summary>The one-line gate result for check runs and commit statuses.</summary>
internal static class StatusText
{
    public static string Of(AnalysisUploadResponse result)
    {
        if (result.BaselineAnalysisId is null)
        {
            return "Baseline established";
        }

        var gate = result.Gate == GateStatus.Passed ? "passed" : "failed";
        return $"Quality gate {gate}: {result.NewIssues} new, {result.FixedIssues} fixed";
    }
}
