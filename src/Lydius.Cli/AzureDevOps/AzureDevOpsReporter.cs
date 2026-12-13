using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.AzureDevOps;

/// <summary>
/// Reports an analysis to Azure DevOps: a status with the gate (on the pull request in pull request builds,
/// else on the commit), and in pull request builds the summary thread and threads on the changed lines
/// (<see cref="MergeRequestReporter"/>). Failures are warnings.
/// </summary>
internal static class AzureDevOpsReporter
{
    /// <summary>Status name; the genre groups it under "code-analysis" in the pull request.</summary>
    public const string StatusName = "lydius";

    public static async Task ReportAsync(
        AzureDevOpsContext context,
        IAzureDevOpsClient azure,
        string scanRoot,
        string commit,
        IReadOnlyList<Finding> findings,
        AnalysisUploadResponse result,
        TextWriter output,
        TextWriter error,
        CancellationToken ct)
    {
        var passed = result.Gate == GateStatus.Passed;
        try
        {
            await azure.SetStatusAsync(
                commit,
                context.PullRequestId,
                new GitStatus(passed ? "succeeded" : "failed", StatusText.Of(result), result.AnalysisUrl, StatusName),
                ct);
            await output.WriteLineAsync(
                ($"Azure DevOps: status \"{StatusName}\" ({(passed ? "succeeded" : "failed")}) on "
                + (context.PullRequestId is { } id ? $"pull request {id}." : $"{MergeRequestReporter.Short(commit)}.")).AsMemory(),
                ct);
        }
        catch (CodeHostException ex)
        {
            MergeRequestReporter.Warn(azure, error, "could not set the status", ex);
        }

        if (context.PullRequestId is { } pullRequest)
        {
            await MergeRequestReporter.ReportAsync(
                azure, pullRequest, RepositoryPaths.Prefix(context.SourcesDirectory, scanRoot), commit, findings, result, output, error, ct);
        }
    }
}
