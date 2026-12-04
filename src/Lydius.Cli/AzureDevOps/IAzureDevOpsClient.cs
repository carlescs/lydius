using Lydius.Cli.Reporting;

namespace Lydius.Cli.AzureDevOps;

/// <summary>An Azure Repos Git repository over REST 7.1: pull request threads and statuses.</summary>
internal interface IAzureDevOpsClient : IMergeRequestHost
{
    /// <summary>Sets the gate on the pull request, or on the commit when there is none.</summary>
    Task SetStatusAsync(string commit, string? pullRequest, GitStatus status, CancellationToken ct);
}

/// <param name="State"><c>succeeded</c> or <c>failed</c>.</param>
internal sealed record GitStatus(string State, string Description, Uri? TargetUrl, string Name, string Genre = "code-analysis");
