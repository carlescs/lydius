using Lydius.Cli.Reporting;

namespace Lydius.Cli.Tests;

/// <summary>
/// A pull or merge request in memory: comments, line threads and the lines it adds. Records calls;
/// <see cref="FailWith"/> makes every call fail with that status code. Comments and threads it creates are <c>Mine</c>.
/// </summary>
internal abstract class FakeMergeRequestHost : IMergeRequestHost
{
    public const string HeadSha = "feedface0000000000000000000000000000beef";

    public abstract string Name { get; }

    public string? PermissionHint => $"{Name} permission hint.";

    public List<string> Calls { get; } = [];

    public int? FailWith { get; set; }

    public string? ThreadStateFailure { get; set; }

    public List<HostComment> Comments { get; } = [];

    public List<HostThread> Threads { get; } = [];

    public List<(string Path, int Line, string Body)> CreatedThreads { get; } = [];

    /// <summary>Added lines by path; <see cref="GetChangedLinesAsync"/> answers null when the head is not <see cref="Head"/>.</summary>
    public Dictionary<string, ChangedFile> Files { get; } = new(StringComparer.Ordinal);

    public string Head { get; set; } = HeadSha;

    public abstract string Describe(string mergeRequest);

    public void AddFile(string path, params int[] addedLines) => Files[path] = new ChangedFile(path, addedLines.ToHashSet());

    public Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct)
    {
        Record($"GET {mergeRequest} comments");
        return Task.FromResult<IReadOnlyList<HostComment>>([.. Comments]);
    }

    public Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct)
    {
        Record($"POST {mergeRequest} comment");
        Comments.Add(new HostComment($"c{Comments.Count + 1000}", true, body));
        return Task.CompletedTask;
    }

    public Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct)
    {
        Record($"PUT {mergeRequest} comment {comment.Id}");
        var index = Comments.FindIndex(c => c.Id == comment.Id);
        Comments[index] = Comments[index] with { Body = body };
        return Task.CompletedTask;
    }

    public Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct)
    {
        Record($"GET {mergeRequest} changes");
        return Task.FromResult(MergeRequestReporter.SameCommit(Head, commit) ? new ChangedLines(Head, Files) : null);
    }

    public Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct)
    {
        Record($"GET {mergeRequest} threads");
        return Task.FromResult<IReadOnlyList<HostThread>>([.. Threads]);
    }

    public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct)
    {
        Record($"POST {mergeRequest} thread {path}:{line}");
        CreatedThreads.Add((path, line, body));
        Threads.Add(new HostThread($"t{Threads.Count}", true, body, false));
        return Task.CompletedTask;
    }

    public Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct)
    {
        Record($"PUT {mergeRequest} thread {thread.Id} resolved={resolved}");
        var index = Threads.FindIndex(t => t.Id == thread.Id);
        Threads[index] = Threads[index] with { Resolved = resolved, Answered = false };
        return Task.CompletedTask;
    }

    public List<(string ThreadId, string Body)> Replies { get; } = [];

    public Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct)
    {
        Record($"POST {mergeRequest} thread {thread.Id} reply");
        Replies.Add((thread.Id, body));
        return Task.CompletedTask;
    }

    protected void Record(string call)
    {
        if (FailWith is { } status)
        {
            throw new CodeHostException(status, $"{Name} answered {status}.");
        }

        Calls.Add(call);
    }
}
