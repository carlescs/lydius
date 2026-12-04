using Lydius.Cli.Reporting;

namespace Lydius.Cli.GitLab;

/// <summary>A GitLab project over REST v4: merge request comments and threads, and commit statuses.</summary>
internal interface IGitLabClient : IMergeRequestHost
{
    Task SetCommitStatusAsync(string sha, CommitStatus status, CancellationToken ct);
}

/// <summary>Body of <c>POST /projects/:id/statuses/:sha</c> (snake_case on the wire).</summary>
/// <param name="State"><c>success</c> or <c>failed</c>.</param>
/// <param name="PipelineId">The running pipeline, so the status shows in it rather than in a pipeline of its own.</param>
internal sealed record CommitStatus(string State, string Name, Uri? TargetUrl, string Description, long? PipelineId);
