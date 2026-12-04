using Lydius.Cli.GitHub;

namespace Lydius.Cli.Tests;

/// <summary>Records GitHub calls: check runs, and the pull request in memory (<see cref="FakeMergeRequestHost"/>).</summary>
internal sealed class FakeGitHub : FakeMergeRequestHost, IGitHubClient
{
    public override string Name => "GitHub";

    public override string Describe(string mergeRequest) => $"pull request #{mergeRequest}";

    public List<GitHubContext> Connections { get; } = [];

    public List<CheckRun> CheckRuns { get; } = [];

    public List<CheckRunOutput> CheckRunUpdates { get; } = [];

    public Task<long> CreateCheckRunAsync(CheckRun run, CancellationToken ct)
    {
        Record("POST check-run");
        CheckRuns.Add(run);
        return Task.FromResult(42L);
    }

    public Task UpdateCheckRunAsync(long checkRunId, CheckRunOutput output, CancellationToken ct)
    {
        Record($"PATCH check-run {checkRunId}");
        CheckRunUpdates.Add(output);
        return Task.CompletedTask;
    }
}
