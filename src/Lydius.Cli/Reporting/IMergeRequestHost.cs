namespace Lydius.Cli.Reporting;

/// <summary>
/// A pull or merge request on a code host, as <see cref="MergeRequestReporter"/> uses it: general comments,
/// the lines the request adds, and comment threads on those lines. Each host maps it onto its own API
/// (GitHub, GitLab, Azure DevOps). Failures throw <see cref="CodeHostException"/>.
/// </summary>
internal interface IMergeRequestHost
{
    /// <summary>The host's name for messages, e.g. <c>GitHub</c>.</summary>
    string Name { get; }

    /// <summary>How the host names a request, e.g. <c>pull request #7</c> or <c>merge request !12</c>.</summary>
    string Describe(string mergeRequest);

    /// <summary>What the token needs when the host refuses a call; null when there is nothing to add.</summary>
    string? PermissionHint { get; }

    /// <summary>The request's general comments (not on a line), oldest first.</summary>
    Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct);

    Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct);

    Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct);

    /// <summary>The lines the request adds, or null when its head is no longer <paramref name="commit"/>.</summary>
    Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct);

    /// <summary>The request's comment threads on lines of its diff.</summary>
    Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct);

    Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct);

    Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct);

    /// <summary>Adds a reply to a line thread, e.g. to say why it was resolved or reopened.</summary>
    Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct);

    /// <summary>
    /// Why the host would not resolve or reopen threads during this scan (GitHub: its GraphQL API refused the
    /// token), so they only carry the CLI's reply and mark; null when nothing was refused.
    /// </summary>
    string? ThreadStateFailure => null;
}

/// <summary>A code host refused or failed a call.</summary>
internal sealed class CodeHostException(int? statusCode, string message, Exception? inner = null) : Exception(message, inner)
{
    public int? StatusCode { get; } = statusCode;
}

/// <param name="Mine">Written by the CI's token (the CLI itself), not by a person.</param>
/// <param name="ThreadId">The thread the comment opens, on hosts where general comments are threads (Azure DevOps).</param>
internal sealed record HostComment(string Id, bool Mine, string Body, string? ThreadId = null);

/// <param name="Id">The host's id of the thread (on GitHub, the review thread's GraphQL node id when known, else <paramref name="CommentId"/>).</param>
/// <param name="Body">The thread's first comment.</param>
/// <param name="CommentId">That comment's id.</param>
/// <param name="Answered">
/// The CLI already replied that it resolved the thread, but the host could not resolve it then (GitHub without
/// GraphQL): the thread is still open and is resolved without another reply.
/// </param>
internal sealed record HostThread(string Id, bool Mine, string Body, bool Resolved, string? CommentId = null, bool Answered = false);

/// <summary>A changed file: its path before the change and the line numbers the change adds.</summary>
internal sealed record ChangedFile(string OldPath, IReadOnlySet<int> AddedLines);

/// <param name="Files">By repository-relative path in the new version.</param>
/// <param name="Context">Whatever the host needs to place a comment (GitLab's diff refs, an Azure DevOps iteration).</param>
internal sealed record ChangedLines(string HeadSha, IReadOnlyDictionary<string, ChangedFile> Files, object? Context = null);
