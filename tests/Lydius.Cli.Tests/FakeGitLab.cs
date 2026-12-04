using Lydius.Cli.GitLab;

namespace Lydius.Cli.Tests;

/// <summary>Records GitLab calls: commit statuses, and the merge request in memory (<see cref="FakeMergeRequestHost"/>).</summary>
internal sealed class FakeGitLab : FakeMergeRequestHost, IGitLabClient
{
    public override string Name => "GitLab";

    public override string Describe(string mergeRequest) => $"merge request !{mergeRequest}";

    public List<GitLabContext> Connections { get; } = [];

    public List<(string Sha, CommitStatus Status)> Statuses { get; } = [];

    public Task SetCommitStatusAsync(string sha, CommitStatus status, CancellationToken ct)
    {
        Record($"POST status {sha}");
        Statuses.Add((sha, status));
        return Task.CompletedTask;
    }
}
