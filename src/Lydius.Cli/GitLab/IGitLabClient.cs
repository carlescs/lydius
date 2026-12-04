namespace Lydius.Cli.GitLab;

/// <summary>The GitLab REST (v4) calls the CLI makes. Failures throw <see cref="GitLabException"/>.</summary>
internal interface IGitLabClient
{
    /// <summary>The token's user, to tell the CLI's own notes from people's.</summary>
    Task<GitLabUser> GetCurrentUserAsync(CancellationToken ct);

    Task SetCommitStatusAsync(string project, string sha, CommitStatus status, CancellationToken ct);

    Task<MergeRequest> GetMergeRequestAsync(string project, int iid, CancellationToken ct);

    /// <summary>The changed files of the merge request's latest version, with their unified diffs.</summary>
    Task<IReadOnlyList<MergeRequestDiff>> ListDiffsAsync(string project, int iid, CancellationToken ct);

    Task<IReadOnlyList<Note>> ListNotesAsync(string project, int iid, CancellationToken ct);

    Task CreateNoteAsync(string project, int iid, string body, CancellationToken ct);

    Task UpdateNoteAsync(string project, int iid, long noteId, string body, CancellationToken ct);

    Task<IReadOnlyList<Discussion>> ListDiscussionsAsync(string project, int iid, CancellationToken ct);

    /// <summary>Starts a discussion on a line of the merge request's diff.</summary>
    Task CreateDiscussionAsync(string project, int iid, string body, DiffPosition position, CancellationToken ct);

    Task ResolveDiscussionAsync(string project, int iid, string discussionId, bool resolved, CancellationToken ct);
}

internal sealed class GitLabException(int? statusCode, string message, Exception? inner = null) : Exception(message, inner)
{
    public int? StatusCode { get; } = statusCode;
}

internal sealed record GitLabUser(long Id, string? Username);

/// <summary>Body of <c>POST /projects/:id/statuses/:sha</c> (snake_case on the wire).</summary>
/// <param name="State"><c>success</c> or <c>failed</c>.</param>
/// <param name="PipelineId">The running pipeline, so the status shows in it rather than in a pipeline of its own.</param>
internal sealed record CommitStatus(string State, string Name, Uri? TargetUrl, string Description, long? PipelineId);

internal sealed record MergeRequest(long Iid, DiffRefs? DiffRefs);

/// <summary>The commits a diff position refers to.</summary>
internal sealed record DiffRefs(string BaseSha, string StartSha, string HeadSha);

internal sealed record MergeRequestDiff(string OldPath, string NewPath, string? Diff, bool DeletedFile);

internal sealed record Note(long Id, string? Body, bool System, GitLabUser? Author, bool Resolvable = false, bool Resolved = false);

internal sealed record Discussion(string Id, IReadOnlyList<Note> Notes);

/// <summary>A line of a merge request's diff, for a diff discussion; only new (added) lines here, so no old line.</summary>
internal sealed record DiffPosition(
    string BaseSha, string StartSha, string HeadSha, string OldPath, string NewPath, int NewLine, string PositionType = "text");
