using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Cli.Reporting;

namespace Lydius.Cli.GitHub;

/// <summary>
/// GitHub REST for one repository, authenticated with a token (in Actions, <c>GITHUB_TOKEN</c>): check runs,
/// the pull request's summary comment, and review comments on its diff. Review threads are resolved over
/// GraphQL, which REST cannot do.
/// </summary>
internal sealed class GitHubApiClient(HttpClient http, string repository) : IGitHubClient
{
    /// <summary>The user <c>GITHUB_TOKEN</c> comments as. It cannot read <c>/user</c>, so its comments are known by this login.</summary>
    public const string ActionsBot = "github-actions[bot]";

    /// <summary>
    /// Marks a review comment the CLI resolved, so the thread reads as resolved even where GraphQL is refused
    /// (and the thread itself stays open); reopening removes the mark.
    /// </summary>
    internal const string ResolvedMarker = "<!-- lydius:resolved -->";

    /// <summary>
    /// The mark of a comment whose thread GitHub would not resolve (GraphQL refused): a later scan that can use
    /// GraphQL resolves the thread, without a second reply, and swaps this for <see cref="ResolvedMarker"/>.
    /// </summary>
    internal const string PendingMarker = "<!-- lydius:resolved:pending -->";

    internal const string ResolvedNote = "**✅ Fixed: Lydius no longer reports this as new.**";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>GraphQL names fields in camelCase.</summary>
    private static readonly JsonSerializerOptions GraphQlJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private const string ThreadsQuery =
        "query($owner: String!, $name: String!, $number: Int!, $after: String) { "
        + "repository(owner: $owner, name: $name) { pullRequest(number: $number) { "
        + "reviewThreads(first: 100, after: $after) { pageInfo { hasNextPage endCursor } "
        + "nodes { id isResolved comments(first: 1) { nodes { databaseId } } } } } } }";

    private const string ResolveMutation = "mutation($id: ID!) { resolveReviewThread(input: { threadId: $id }) { thread { id } } }";

    private const string UnresolveMutation = "mutation($id: ID!) { unresolveReviewThread(input: { threadId: $id }) { thread { id } } }";

    private readonly CodeHostHttp api = new(http, "GitHub", Json);
    private readonly CodeHostHttp graphQl = new(http, "GitHub", GraphQlJson);
    private readonly string repo = $"repos/{repository}";
    private string? me;
    private bool meKnown;

    /// <summary>Turned off by the first failed GraphQL call (e.g. a token or GitHub Enterprise Server that refuses it).</summary>
    private bool useGraphQl = true;

    public string? ThreadStateFailure { get; private set; }

    public string Name => "GitHub";

    public string? PermissionHint =>
        "the workflow needs `permissions: checks: write, pull-requests: write`. "
        + "Pull requests from forks only get a read-only token; the exit code still reports the gate.";

    public string Describe(string mergeRequest) => $"pull request #{mergeRequest}";

    public async Task<long> CreateCheckRunAsync(CheckRun run, CancellationToken ct) =>
        (await api.SendAsync<IdOnly>(HttpMethod.Post, $"{repo}/check-runs", run, ct)).Id;

    public Task UpdateCheckRunAsync(long checkRunId, CheckRunOutput output, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Patch, $"{repo}/check-runs/{checkRunId}", new { output }, ct);

    public async Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct)
    {
        var comments = await api.ListAsync<Comment>($"{repo}/issues/{Number(mergeRequest)}/comments", ct);
        var login = await MeAsync(ct);
        return [.. comments.Select(c => new HostComment(c.Id.ToString(CultureInfo.InvariantCulture), IsMine(c.User, login), c.Body ?? string.Empty))];
    }

    public Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Post, $"{repo}/issues/{Number(mergeRequest)}/comments", new { body }, ct);

    public Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Patch, $"{repo}/issues/comments/{comment.Id}", new { body }, ct);

    public async Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct)
    {
        var pull = await api.SendAsync<Pull>(HttpMethod.Get, $"{repo}/pulls/{Number(mergeRequest)}", null, ct);
        if (!MergeRequestReporter.SameCommit(pull.Head.Sha, commit))
        {
            return null;
        }

        // GitHub lists at most 3,000 files, and very large patches come without a patch: those get no comments.
        var files = (await api.ListAsync<PullFile>($"{repo}/pulls/{Number(mergeRequest)}/files", ct))
            .Where(f => f.Status != "removed")
            .GroupBy(f => f.Filename, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => new ChangedFile(g.First().PreviousFilename ?? g.Key, UnifiedDiff.AddedLines(g.First().Patch)),
                StringComparer.Ordinal);
        return new ChangedLines(pull.Head.Sha, files);
    }

    public async Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct)
    {
        var comments = await api.ListAsync<ReviewComment>($"{repo}/pulls/{Number(mergeRequest)}/comments", ct);
        var login = await MeAsync(ct);
        var threads = await ReviewThreadsAsync(mergeRequest, ct);
        return [.. comments
            .Where(c => c.InReplyToId is null)
            .Select(c =>
            {
                var body = c.Body ?? string.Empty;
                var id = c.Id.ToString(CultureInfo.InvariantCulture);
                var pending = body.Contains(PendingMarker, StringComparison.Ordinal);
                var marked = pending || body.Contains(ResolvedMarker, StringComparison.Ordinal);
                if (!threads.TryGetValue(c.Id, out var thread))
                {
                    return new HostThread(id, IsMine(c.User, login), body, marked, id);
                }

                // A thread the CLI could not resolve before is resolved now; one a person reopened after the CLI resolved it stays open.
                return pending && !thread.IsResolved
                    ? new HostThread(thread.Id, IsMine(c.User, login), body, Resolved: false, id, Answered: true)
                    : new HostThread(thread.Id, IsMine(c.User, login), body, marked || thread.IsResolved, id);
            })];
    }

    public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Post,
            $"{repo}/pulls/{Number(mergeRequest)}/comments",
            new { body, commit_id = changes.HeadSha, path, line, side = "RIGHT" },
            ct);

    /// <summary>
    /// Resolves or reopens the review thread over GraphQL, then marks the comment (<see cref="MarkResolved"/>): as
    /// pending when GitHub would not resolve the thread, so a later scan tries again.
    /// </summary>
    public async Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct)
    {
        var onGitHub = false;
        if (useGraphQl && thread.CommentId is not null && thread.Id != thread.CommentId)
        {
            try
            {
                await GraphQlAsync<JsonElement>(resolved ? ResolveMutation : UnresolveMutation, new { id = thread.Id }, ct);
                onGitHub = true;
            }
            catch (CodeHostException ex)
            {
                StopGraphQl(ex); // the mark still says it is resolved
            }
        }

        await api.SendAsync(
            HttpMethod.Patch, $"{repo}/pulls/comments/{thread.CommentId}", new { body = MarkResolved(thread.Body, resolved, pending: !onGitHub) }, ct);
    }

    public Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Post, $"{repo}/pulls/{Number(mergeRequest)}/comments/{thread.CommentId}/replies", new { body }, ct);

    /// <summary>The pull request's review threads by their first comment's id; empty when GraphQL fails.</summary>
    private async Task<Dictionary<long, ReviewThread>> ReviewThreadsAsync(string mergeRequest, CancellationToken ct)
    {
        var threads = new Dictionary<long, ReviewThread>();
        if (!useGraphQl
            || !int.TryParse(mergeRequest, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            || repository.Split('/') is not [var owner, var name])
        {
            return threads;
        }

        try
        {
            string? after = null;
            for (var page = 0; page < CodeHostHttp.MaxPages; page++)
            {
                var data = await GraphQlAsync<ThreadsData>(ThreadsQuery, new { owner, name, number, after }, ct);
                var connection = data.Repository?.PullRequest?.ReviewThreads;
                foreach (var node in connection?.Nodes ?? [])
                {
                    if (node.Comments?.Nodes is [{ DatabaseId: { } first }, ..])
                    {
                        threads[first] = node;
                    }
                }

                if (connection?.PageInfo is not { HasNextPage: true, EndCursor: { } cursor })
                {
                    break;
                }

                after = cursor;
            }
        }
        catch (CodeHostException ex)
        {
            StopGraphQl(ex);
            threads.Clear();
        }

        return threads;
    }

    private void StopGraphQl(CodeHostException ex)
    {
        useGraphQl = false;
        ThreadStateFailure ??= $"Review threads are resolved over GraphQL, and that failed: {ex.Message.TrimEnd('.')}. "
            + "The comments are marked as fixed, and the next scan that can use GraphQL resolves their threads.";
    }

    private async Task<T> GraphQlAsync<T>(string query, object variables, CancellationToken ct)
    {
        var response = await graphQl.SendAsync<GraphQlResponse<T>>(HttpMethod.Post, GraphQlPath(), new { query, variables }, ct);
        if (response.Errors is [_, ..] || response.Data is null)
        {
            throw new CodeHostException(null, $"GitHub refused a GraphQL request: {response.Errors?.FirstOrDefault()?.Message ?? "no data"}");
        }

        return response.Data;
    }

    /// <summary><c>graphql</c> next to github.com's REST root; <c>/api/graphql</c> next to GitHub Enterprise Server's <c>/api/v3</c>.</summary>
    private string GraphQlPath() =>
        http.BaseAddress?.AbsolutePath.EndsWith("/api/v3/", StringComparison.OrdinalIgnoreCase) == true ? "../graphql" : "graphql";

    /// <summary>
    /// Adds the fixed mark after the first line (the finding marker), or takes it out; <paramref name="pending"/>
    /// marks it with <see cref="PendingMarker"/>, for a thread GitHub has not resolved.
    /// </summary>
    internal static string MarkResolved(string body, bool resolved, bool pending = false)
    {
        var unmarked = body
            .Replace($"{ResolvedMarker}\n{ResolvedNote}\n\n", string.Empty, StringComparison.Ordinal)
            .Replace($"{PendingMarker}\n{ResolvedNote}\n\n", string.Empty, StringComparison.Ordinal);
        if (!resolved)
        {
            return unmarked;
        }

        var mark = $"{(pending ? PendingMarker : ResolvedMarker)}\n{ResolvedNote}\n\n";
        var newline = unmarked.IndexOf('\n', StringComparison.Ordinal);
        return newline < 0 ? $"{unmarked}\n{mark}" : $"{unmarked[..(newline + 1)]}{mark}{unmarked[(newline + 1)..]}";
    }

    /// <summary>The token's login; null for <c>GITHUB_TOKEN</c>, which may not read <c>/user</c>.</summary>
    private async Task<string?> MeAsync(CancellationToken ct)
    {
        if (!meKnown)
        {
            try
            {
                me = (await api.SendAsync<User>(HttpMethod.Get, "user", null, ct)).Login;
            }
            catch (CodeHostException ex) when (ex.StatusCode is 403 or 401)
            {
                me = null;
            }

            meKnown = true;
        }

        return me;
    }

    private static bool IsMine(User? user, string? login) =>
        string.Equals(user?.Login, login ?? ActionsBot, StringComparison.OrdinalIgnoreCase);

    private static string Number(string mergeRequest) => Uri.EscapeDataString(mergeRequest);

    public static HttpClient CreateHttpClient(Uri apiUrl, string token)
    {
        var http = CodeHostHttp.CreateClient(apiUrl);
        http.DefaultRequestHeaders.Accept.Clear();
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private sealed record IdOnly(long Id);

    private sealed record User(string Login);

    private sealed record Comment(long Id, string? Body, User? User);

    private sealed record ReviewComment(long Id, string? Body, User? User, long? InReplyToId);

    private sealed record Pull(PullHead Head);

    private sealed record PullHead(string Sha);

    private sealed record GraphQlResponse<T>(T? Data, List<GraphQlError>? Errors);

    private sealed record GraphQlError(string? Message);

    private sealed record ThreadsData(GraphQlRepository? Repository);

    private sealed record GraphQlRepository(GraphQlPull? PullRequest);

    private sealed record GraphQlPull(ThreadConnection? ReviewThreads);

    private sealed record ThreadConnection(PageInfo? PageInfo, List<ReviewThread>? Nodes);

    private sealed record PageInfo(bool HasNextPage, string? EndCursor);

    private sealed record ReviewThread(string Id, bool IsResolved, CommentConnection? Comments);

    private sealed record CommentConnection(List<CommentNode>? Nodes);

    private sealed record CommentNode(long? DatabaseId);

    private sealed record PullFile(string Filename, string Status, string? Patch, string? PreviousFilename);
}
