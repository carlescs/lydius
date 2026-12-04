using Lydius.Cli.AzureDevOps;

namespace Lydius.Cli.Tests;

/// <summary>Records Azure DevOps calls: statuses, and the pull request in memory (<see cref="FakeMergeRequestHost"/>).</summary>
internal sealed class FakeAzureDevOps : FakeMergeRequestHost, IAzureDevOpsClient
{
    public override string Name => "Azure DevOps";

    public override string Describe(string mergeRequest) => $"pull request {mergeRequest}";

    public List<AzureDevOpsContext> Connections { get; } = [];

    public List<(string Commit, string? PullRequest, GitStatus Status)> Statuses { get; } = [];

    public Task SetStatusAsync(string commit, string? pullRequest, GitStatus status, CancellationToken ct)
    {
        Record($"POST status {pullRequest ?? commit}");
        Statuses.Add((commit, pullRequest, status));
        return Task.CompletedTask;
    }
}
