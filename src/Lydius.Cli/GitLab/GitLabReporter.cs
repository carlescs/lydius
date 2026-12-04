using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.GitLab;

/// <summary>
/// Reports an analysis to GitLab: a commit status with the gate, and in merge request pipelines the summary
/// note and discussions on the changed lines (<see cref="MergeRequestReporter"/>). Failures are warnings.
/// </summary>
internal static class GitLabReporter
{
    public const string StatusName = "Lydius";

    private const int MaxDescriptionLength = 255;

    public static async Task ReportAsync(
        GitLabContext context,
        IGitLabClient gitlab,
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
            await gitlab.SetCommitStatusAsync(
                commit,
                new CommitStatus(
                    passed ? "success" : "failed",
                    StatusName,
                    result.AnalysisUrl,
                    MergeRequestReporter.Truncate(StatusText.Of(result), MaxDescriptionLength),
                    context.PipelineId),
                ct);
            await output.WriteLineAsync($"GitLab: commit status \"{StatusName}\" ({(passed ? "success" : "failed")}) on {MergeRequestReporter.Short(commit)}.".AsMemory(), ct);
        }
        catch (CodeHostException ex)
        {
            MergeRequestReporter.Warn(gitlab, error, "could not set the commit status", ex);
        }

        if (context.MergeRequestIid is { } iid)
        {
            await MergeRequestReporter.ReportAsync(
                gitlab,
                iid.ToString(System.Globalization.CultureInfo.InvariantCulture),
                RepositoryPaths.Prefix(context.ProjectDir, scanRoot),
                commit,
                findings,
                result,
                output,
                error,
                ct);
        }
    }
}
