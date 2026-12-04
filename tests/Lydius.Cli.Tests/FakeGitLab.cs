using Lydius.Cli.GitLab;

namespace Lydius.Cli.Tests;

/// <summary>
/// Records GitLab calls and keeps notes and discussions in memory. <see cref="FailWith"/> makes every call
/// fail with that status code. The token's user is <see cref="Me"/>.
/// </summary>
internal sealed class FakeGitLab : IGitLabClient
{
    public static readonly GitLabUser Me = new(77, "project_1_bot");

    public List<(Uri ApiUrl, string Token)> Connections { get; } = [];

    public List<(string Sha, CommitStatus Status)> Statuses { get; } = [];

    public List<Note> Notes { get; } = [];

    public List<Discussion> Discussions { get; } = [];

    public List<(string Body, DiffPosition Position)> CreatedDiscussions { get; } = [];

    public List<string> Calls { get; } = [];

    public DiffRefs? DiffRefs { get; set; } = new("base0000000", "start000000", "feedface0000000000000000000000000000beef");

    public List<MergeRequestDiff> Diffs { get; } = [];

    public int? FailWith { get; set; }

    public Task<GitLabUser> GetCurrentUserAsync(CancellationToken ct)
    {
        Record("GET user");
        return Task.FromResult(Me);
    }

    public Task SetCommitStatusAsync(string project, string sha, CommitStatus status, CancellationToken ct)
    {
        Record($"POST {project} status {sha}");
        Statuses.Add((sha, status));
        return Task.CompletedTask;
    }

    public Task<MergeRequest> GetMergeRequestAsync(string project, int iid, CancellationToken ct)
    {
        Record($"GET {project} !{iid}");
        return Task.FromResult(new MergeRequest(iid, DiffRefs));
    }

    public Task<IReadOnlyList<MergeRequestDiff>> ListDiffsAsync(string project, int iid, CancellationToken ct)
    {
        Record($"GET {project} !{iid} diffs");
        return Task.FromResult<IReadOnlyList<MergeRequestDiff>>([.. Diffs]);
    }

    public Task<IReadOnlyList<Note>> ListNotesAsync(string project, int iid, CancellationToken ct)
    {
        Record($"GET {project} !{iid} notes");
        return Task.FromResult<IReadOnlyList<Note>>([.. Notes]);
    }

    public Task CreateNoteAsync(string project, int iid, string body, CancellationToken ct)
    {
        Record($"POST {project} !{iid} note");
        Notes.Add(new Note(Notes.Count + 1000, body, false, Me));
        return Task.CompletedTask;
    }

    public Task UpdateNoteAsync(string project, int iid, long noteId, string body, CancellationToken ct)
    {
        Record($"PUT {project} !{iid} note {noteId}");
        var index = Notes.FindIndex(n => n.Id == noteId);
        Notes[index] = Notes[index] with { Body = body };
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Discussion>> ListDiscussionsAsync(string project, int iid, CancellationToken ct)
    {
        Record($"GET {project} !{iid} discussions");
        return Task.FromResult<IReadOnlyList<Discussion>>([.. Discussions]);
    }

    public Task CreateDiscussionAsync(string project, int iid, string body, DiffPosition position, CancellationToken ct)
    {
        Record($"POST {project} !{iid} discussion {position.NewPath}:{position.NewLine}");
        CreatedDiscussions.Add((body, position));
        Discussions.Add(new Discussion($"d{Discussions.Count}", [new Note(Discussions.Count + 5000, body, false, Me, Resolvable: true)]));
        return Task.CompletedTask;
    }

    public Task ResolveDiscussionAsync(string project, int iid, string discussionId, bool resolved, CancellationToken ct)
    {
        Record($"PUT {project} !{iid} discussion {discussionId} resolved={resolved}");
        var index = Discussions.FindIndex(d => d.Id == discussionId);
        Discussions[index] = Discussions[index] with { Notes = [Discussions[index].Notes[0] with { Resolved = resolved }] };
        return Task.CompletedTask;
    }

    private void Record(string call)
    {
        if (FailWith is { } status)
        {
            throw new GitLabException(status, $"GitLab answered {status}.");
        }

        Calls.Add(call);
    }
}
