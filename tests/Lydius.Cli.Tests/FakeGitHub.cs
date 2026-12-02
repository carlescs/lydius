using Lydius.Cli.GitHub;

namespace Lydius.Cli.Tests;

/// <summary>Records GitHub calls. <see cref="FailWith"/> makes every call fail with that status code.</summary>
internal sealed class FakeGitHub : IGitHubClient
{
    public List<(Uri ApiUrl, string Token)> Connections { get; } = [];

    public List<CheckRun> CheckRuns { get; } = [];

    public List<CheckRunOutput> CheckRunUpdates { get; } = [];

    public List<IssueComment> Comments { get; } = [];

    public List<string> Calls { get; } = [];

    public int? FailWith { get; set; }

    public Task<long> CreateCheckRunAsync(string repository, CheckRun run, CancellationToken ct)
    {
        Record($"POST {repository} check-run");
        CheckRuns.Add(run);
        return Task.FromResult(42L);
    }

    public Task UpdateCheckRunAsync(string repository, long checkRunId, CheckRunOutput output, CancellationToken ct)
    {
        Record($"PATCH {repository} check-run {checkRunId}");
        CheckRunUpdates.Add(output);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<IssueComment>> ListCommentsAsync(string repository, int issueNumber, CancellationToken ct)
    {
        Record($"GET {repository} #{issueNumber} comments");
        return Task.FromResult<IReadOnlyList<IssueComment>>([.. Comments]);
    }

    public Task CreateCommentAsync(string repository, int issueNumber, string body, CancellationToken ct)
    {
        Record($"POST {repository} #{issueNumber} comment");
        Comments.Add(new IssueComment(Comments.Count + 1000, body, new IssueCommentUser("github-actions[bot]", "Bot")));
        return Task.CompletedTask;
    }

    public Task UpdateCommentAsync(string repository, long commentId, string body, CancellationToken ct)
    {
        Record($"PATCH {repository} comment {commentId}");
        var index = Comments.FindIndex(c => c.Id == commentId);
        Comments[index] = Comments[index] with { Body = body };
        return Task.CompletedTask;
    }

    private void Record(string call)
    {
        if (FailWith is { } status)
        {
            throw new GitHubException(status, $"GitHub answered {status}.");
        }

        Calls.Add(call);
    }
}
