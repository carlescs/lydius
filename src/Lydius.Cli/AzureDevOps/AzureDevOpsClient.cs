using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Cli.Reporting;

namespace Lydius.Cli.AzureDevOps;

/// <summary>
/// One Azure Repos Git repository (Azure DevOps Services or Server, REST 7.1), from the collection URL, with
/// the pipeline's <c>System.AccessToken</c>: pull request statuses, threads and file diffs. The build
/// service needs "Contribute to pull requests" on the repository.
/// </summary>
internal sealed class AzureDevOpsClient : IAzureDevOpsClient
{
    private const string Version = "api-version=7.1";
    private const int FilesPerDiffRequest = 10;
    private const int MaxFiles = 500;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly CodeHostHttp api;
    private readonly string repositoryPath;
    private string? me;

    /// <param name="http">With the collection URL (<c>SYSTEM_COLLECTIONURI</c>) as its base address.</param>
    public AzureDevOpsClient(HttpClient http, string project, string repositoryId)
    {
        api = new CodeHostHttp(http, "Azure DevOps", Json);
        repositoryPath = $"{Uri.EscapeDataString(project)}/_apis/git/repositories/{Uri.EscapeDataString(repositoryId)}";
    }

    public string Name => "Azure DevOps";

    public string? PermissionHint =>
        "map the token into the step (env: SYSTEM_ACCESSTOKEN: $(System.AccessToken)) and allow the project's build service "
        + "\"Contribute to pull requests\" on the repository; the exit code still reports the gate.";

    public string Describe(string mergeRequest) => $"pull request {mergeRequest}";

    public Task SetStatusAsync(string commit, string? pullRequest, GitStatus status, CancellationToken ct)
    {
        var body = new { state = status.State, description = status.Description, targetUrl = status.TargetUrl, context = new { name = status.Name, genre = status.Genre } };
        var path = pullRequest is null
            ? $"{repositoryPath}/commits/{Uri.EscapeDataString(commit)}/statuses?{Version}"
            : $"{PullRequest(pullRequest)}/statuses?{Version}";
        return api.SendAsync(HttpMethod.Post, path, body, ct);
    }

    public async Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct)
    {
        var threads = await ThreadsAsync(mergeRequest, ct);
        var mine = await MeAsync(ct);
        return [.. threads
            .Where(t => t.ThreadContext is not { ValueKind: JsonValueKind.Object } && t.Comments is [var first, ..] && IsText(first.CommentType))
            .Select(t => new HostComment(Id(t.Comments![0].Id), IsMine(t.Comments[0].Author, mine), t.Comments[0].Content ?? string.Empty, Id(t.Id)))];
    }

    public Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct) =>
        // No status: a summary is not something to resolve, and must not block a "comments resolved" policy.
        api.SendAsync(HttpMethod.Post, $"{PullRequest(mergeRequest)}/threads?{Version}", new { comments = new[] { Comment(body) } }, ct);

    public Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Patch, $"{PullRequest(mergeRequest)}/threads/{comment.ThreadId}/comments/{comment.Id}?{Version}", new { content = body }, ct);

    public async Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct)
    {
        var iterations = await api.SendAsync<ListOf<Iteration>>(HttpMethod.Get, $"{PullRequest(mergeRequest)}/iterations?{Version}", null, ct);
        if (iterations.Value.MaxBy(i => i.Id) is not { SourceRefCommit.CommitId: { } head, CommonRefCommit.CommitId: { } common } latest
            || !MergeRequestReporter.SameCommit(head, commit))
        {
            return null;
        }

        var changes = await api.SendAsync<IterationChanges>(
            HttpMethod.Get, $"{PullRequest(mergeRequest)}/iterations/{latest.Id}/changes?$top={MaxFiles}&$compareTo=0&{Version}", null, ct);
        var changed = changes.ChangeEntries
            .Where(c => c.Item?.Path is not null && !IsDelete(c.ChangeType)
                && c.Item.GitObjectType is null or "blob")
            .Select(c => (Path: c.Item!.Path!, OriginalPath: c.OriginalPath ?? c.SourceServerItem ?? c.Item.Path!))
            .DistinctBy(c => c.Path, StringComparer.Ordinal)
            .ToList();

        var files = new Dictionary<string, ChangedFile>(StringComparer.Ordinal);
        foreach (var batch in changed.Chunk(FilesPerDiffRequest))
        {
            var diffs = await api.SendAsync<List<FileDiff>>(
                HttpMethod.Post,
                $"{repositoryPath}/filediffs?{Version}",
                new
                {
                    baseVersionCommit = common,
                    targetVersionCommit = head,
                    fileDiffParams = batch.Select(c => new { path = c.Path, originalPath = c.OriginalPath }),
                },
                ct);
            foreach (var diff in diffs.Where(d => d.Path is not null))
            {
                var added = new HashSet<int>();
                foreach (var block in diff.LineDiffBlocks ?? [])
                {
                    if (IsAddOrEdit(block.ChangeType))
                    {
                        for (var line = block.ModifiedLineNumberStart; line < block.ModifiedLineNumberStart + block.ModifiedLinesCount; line++)
                        {
                            added.Add(line);
                        }
                    }
                }

                files[Relative(diff.Path!)] = new ChangedFile(Relative(diff.OriginalPath ?? diff.Path!), added);
            }
        }

        return new ChangedLines(head, files, latest.Id);
    }

    public async Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct)
    {
        var threads = await ThreadsAsync(mergeRequest, ct);
        var mine = await MeAsync(ct);
        return [.. threads
            .Where(t => t.ThreadContext is { ValueKind: JsonValueKind.Object } && t.Comments is [_, ..])
            .Select(t => new HostThread(
                Id(t.Id), IsMine(t.Comments![0].Author, mine), t.Comments[0].Content ?? string.Empty, IsResolved(t.Status), Id(t.Comments[0].Id)))];
    }

    public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct)
    {
        var iteration = (int)changes.Context!;
        var position = new { line, offset = 1 };
        var thread = new
        {
            comments = new[] { Comment(body) },
            status = ActiveStatus,
            threadContext = new { filePath = "/" + path, rightFileStart = position, rightFileEnd = position },
            pullRequestThreadContext = new { iterationContext = new { firstComparingIteration = 1, secondComparingIteration = iteration } },
        };
        return api.SendAsync(HttpMethod.Post, $"{PullRequest(mergeRequest)}/threads?{Version}", thread, ct);
    }

    public Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Patch, $"{PullRequest(mergeRequest)}/threads/{thread.Id}?{Version}", new { status = resolved ? FixedStatus : ActiveStatus }, ct);

    public Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Post,
            $"{PullRequest(mergeRequest)}/threads/{thread.Id}/comments?{Version}",
            new { parentCommentId = long.Parse(thread.CommentId ?? "1", CultureInfo.InvariantCulture), content = body, commentType = TextComment },
            ct);

    private async Task<List<Thread>> ThreadsAsync(string mergeRequest, CancellationToken ct) =>
        [.. (await api.SendAsync<ListOf<Thread>>(HttpMethod.Get, $"{PullRequest(mergeRequest)}/threads?{Version}", null, ct)).Value
            .Where(t => !t.IsDeleted)];

    /// <summary>The token's identity (the project's build service), to tell the CLI's own threads from people's.</summary>
    private async Task<string> MeAsync(CancellationToken ct) =>
        me ??= (await api.SendAsync<ConnectionData>(HttpMethod.Get, "_apis/connectionData", null, ct)).AuthenticatedUser.Id;

    private static bool IsMine(Identity? author, string me) => string.Equals(author?.Id, me, StringComparison.OrdinalIgnoreCase);

    private string PullRequest(string id) => $"{repositoryPath}/pullRequests/{Uri.EscapeDataString(id)}";

    // Enums go out as numbers, as Azure DevOps documents them, and come back as names (or numbers).
    private const int TextComment = 1;
    private const int ActiveStatus = 1;
    private const int FixedStatus = 2;

    private static object Comment(string content) => new { parentCommentId = 0, content, commentType = TextComment };

    private static bool IsText(JsonElement type) => Is(type, "text", 1);

    /// <summary>Fixed, won't fix, closed or by design.</summary>
    private static bool IsResolved(JsonElement status) =>
        Is(status, "fixed", 2) || Is(status, "wontFix", 3) || Is(status, "closed", 4) || Is(status, "byDesign", 5);

    private static bool Is(JsonElement value, string name, int number) => value.ValueKind switch
    {
        JsonValueKind.Number => value.TryGetInt32(out var n) && n == number,
        JsonValueKind.String => string.Equals(value.GetString(), name, StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    private static string Id(long id) => id.ToString(CultureInfo.InvariantCulture);

    private static string Relative(string path) => path.TrimStart('/');

    /// <param name="collectionUrl"><c>SYSTEM_COLLECTIONURI</c>.</param>
    public static HttpClient CreateHttpClient(Uri collectionUrl, string token)
    {
        var http = CodeHostHttp.CreateClient(collectionUrl);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    /// <summary><c>LineDiffBlockChangeType</c>: add (1) or edit (3), sent as a name or a number.</summary>
    /// <summary><c>VersionControlChangeType</c> flags: names like <c>delete, sourceRename</c>, or a number with 16 for delete.</summary>
    private static bool IsDelete(JsonElement changeType) => changeType.ValueKind switch
    {
        JsonValueKind.Number => changeType.TryGetInt32(out var flags) && (flags & 16) != 0,
        JsonValueKind.String => changeType.GetString()?.Contains("delete", StringComparison.OrdinalIgnoreCase) == true,
        _ => false,
    };

    private static bool IsAddOrEdit(JsonElement changeType) => Is(changeType, "add", 1) || Is(changeType, "edit", 3);

    private sealed record ListOf<T>(List<T> Value);

    private sealed record ConnectionData(Identity AuthenticatedUser);

    private sealed record Identity(string Id);

    private sealed record Thread(long Id, JsonElement Status, bool IsDeleted, JsonElement? ThreadContext, List<ThreadComment>? Comments);

    private sealed record ThreadComment(long Id, string? Content, JsonElement CommentType, Identity? Author);

    private sealed record CommitRef(string? CommitId);

    private sealed record Iteration(int Id, CommitRef? SourceRefCommit, CommitRef? CommonRefCommit);

    private sealed record IterationChanges(List<ChangeEntry> ChangeEntries);

    private sealed record ChangeEntry(JsonElement ChangeType, ChangeItem? Item, string? OriginalPath, string? SourceServerItem);

    private sealed record ChangeItem(string? Path, string? GitObjectType);

    private sealed record FileDiff(string? Path, string? OriginalPath, List<LineDiffBlock>? LineDiffBlocks);

    private sealed record LineDiffBlock(JsonElement ChangeType, int ModifiedLineNumberStart, int ModifiedLinesCount);
}
