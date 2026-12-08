using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Cli.Reporting;

namespace Lydius.Cli.GitLab;

/// <summary>
/// GitLab REST v4 for one project, with a project, group or personal access token (<c>PRIVATE-TOKEN</c>,
/// <c>api</c> scope): commit statuses, merge request notes and diff discussions.
/// </summary>
internal sealed class GitLabApiClient(HttpClient http, string project) : IGitLabClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly CodeHostHttp api = new(http, "GitLab", Json);
    private readonly string projectPath = "projects/" + Uri.EscapeDataString(project);
    private long? me;

    public string Name => "GitLab";

    public string? PermissionHint =>
        $"${GitLabContext.TokenVariable} needs the `api` scope and at least the Developer role on the project; the exit code still reports the gate.";

    public string Describe(string mergeRequest) => $"merge request !{mergeRequest}";

    public Task SetCommitStatusAsync(string sha, CommitStatus status, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Post, $"{projectPath}/statuses/{Uri.EscapeDataString(sha)}", status, ct);

    public async Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct)
    {
        var notes = await api.ListAsync<Note>($"{MergeRequest(mergeRequest)}/notes?sort=asc&order_by=created_at", ct);
        var mine = await MeAsync(ct);
        return [.. notes
            .Where(n => !n.System && n.Type is null)
            .Select(n => new HostComment(n.Id.ToString(CultureInfo.InvariantCulture), n.Author?.Id == mine, n.Body ?? string.Empty))];
    }

    public Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Post, $"{MergeRequest(mergeRequest)}/notes", new { body }, ct);

    public Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Put, $"{MergeRequest(mergeRequest)}/notes/{comment.Id}", new { body }, ct);

    public async Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct)
    {
        var request = await api.SendAsync<MergeRequestInfo>(HttpMethod.Get, MergeRequest(mergeRequest), null, ct);
        if (request.DiffRefs is not { } refs || !MergeRequestReporter.SameCommit(refs.HeadSha, commit))
        {
            return null;
        }

        var files = (await api.ListAsync<FileDiff>($"{MergeRequest(mergeRequest)}/diffs", ct))
            .Where(d => !d.DeletedFile)
            .GroupBy(d => d.NewPath, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new ChangedFile(g.First().OldPath, UnifiedDiff.AddedLines(g.First().Diff)), StringComparer.Ordinal);
        return new ChangedLines(refs.HeadSha, files, refs);
    }

    public async Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct)
    {
        var discussions = await api.ListAsync<Discussion>($"{MergeRequest(mergeRequest)}/discussions", ct);
        var mine = await MeAsync(ct);
        return [.. discussions
            .Where(d => d.Notes is [{ Type: "DiffNote" }, ..])
            .Select(d => new HostThread(d.Id, d.Notes[0].Author?.Id == mine, d.Notes[0].Body ?? string.Empty, d.Notes[0].Resolved))];
    }

    public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct)
    {
        var refs = (DiffRefs)changes.Context!;
        var position = new
        {
            position_type = "text",
            base_sha = refs.BaseSha,
            start_sha = refs.StartSha,
            head_sha = refs.HeadSha,
            old_path = changes.Files[path].OldPath,
            new_path = path,
            new_line = line,
        };
        return api.SendAsync(HttpMethod.Post, $"{MergeRequest(mergeRequest)}/discussions", new { body, position }, ct);
    }

    public Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Put,
            $"{MergeRequest(mergeRequest)}/discussions/{Uri.EscapeDataString(thread.Id)}?resolved={(resolved ? "true" : "false")}",
            null,
            ct);

    public Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Post, $"{MergeRequest(mergeRequest)}/discussions/{Uri.EscapeDataString(thread.Id)}/notes", new { body }, ct);

    /// <summary>The token's user, to tell the CLI's own notes from people's.</summary>
    private async Task<long> MeAsync(CancellationToken ct) => me ??= (await api.SendAsync<User>(HttpMethod.Get, "user", null, ct)).Id;

    private string MergeRequest(string iid) => $"{projectPath}/merge_requests/{Uri.EscapeDataString(iid)}";

    /// <param name="apiUrl">The v4 API root, e.g. <c>https://gitlab.com/api/v4</c> (<c>CI_API_V4_URL</c>).</param>
    public static HttpClient CreateHttpClient(Uri apiUrl, string token)
    {
        var http = CodeHostHttp.CreateClient(apiUrl);
        http.DefaultRequestHeaders.Add("PRIVATE-TOKEN", token);
        return http;
    }

    private sealed record User(long Id);

    private sealed record Note(long Id, string? Body, bool System, User? Author, string? Type = null, bool Resolved = false);

    private sealed record Discussion(string Id, IReadOnlyList<Note> Notes);

    private sealed record MergeRequestInfo(DiffRefs? DiffRefs);

    internal sealed record DiffRefs(string BaseSha, string StartSha, string HeadSha);

    private sealed record FileDiff(string OldPath, string NewPath, string? Diff, bool DeletedFile);
}
