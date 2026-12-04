using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Cli.Reporting;

namespace Lydius.Cli.GitHub;

/// <summary>
/// GitHub REST for one repository, authenticated with a token (in Actions, <c>GITHUB_TOKEN</c>): check runs,
/// the pull request's summary comment, and review comments on its diff.
/// </summary>
internal sealed class GitHubApiClient(HttpClient http, string repository) : IGitHubClient
{
    /// <summary>The user <c>GITHUB_TOKEN</c> comments as. It cannot read <c>/user</c>, so its comments are known by this login.</summary>
    public const string ActionsBot = "github-actions[bot]";

    /// <summary>
    /// GitHub's REST API cannot resolve review threads, so a resolved thread is one whose comment the CLI
    /// marked as fixed; reopening removes the mark.
    /// </summary>
    internal const string ResolvedMarker = "<!-- lydius:resolved -->";

    internal const string ResolvedNote = "**✅ Fixed: Lydius no longer reports this as new.**";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly CodeHostHttp api = new(http, "GitHub", Json);
    private readonly string repo = $"repos/{repository}";
    private string? me;
    private bool meKnown;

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
        return [.. comments
            .Where(c => c.InReplyToId is null)
            .Select(c =>
            {
                var body = c.Body ?? string.Empty;
                var id = c.Id.ToString(CultureInfo.InvariantCulture);
                return new HostThread(id, IsMine(c.User, login), body, body.Contains(ResolvedMarker, StringComparison.Ordinal), id);
            })];
    }

    public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct) =>
        api.SendAsync(
            HttpMethod.Post,
            $"{repo}/pulls/{Number(mergeRequest)}/comments",
            new { body, commit_id = changes.HeadSha, path, line, side = "RIGHT" },
            ct);

    public Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct) =>
        api.SendAsync(HttpMethod.Patch, $"{repo}/pulls/comments/{thread.CommentId}", new { body = MarkResolved(thread.Body, resolved) }, ct);

    /// <summary>Adds the fixed mark after the first line (the finding marker), or takes it out.</summary>
    internal static string MarkResolved(string body, bool resolved)
    {
        var unmarked = body.Replace($"{ResolvedMarker}\n{ResolvedNote}\n\n", string.Empty, StringComparison.Ordinal);
        if (!resolved)
        {
            return unmarked;
        }

        var newline = unmarked.IndexOf('\n', StringComparison.Ordinal);
        return newline < 0
            ? $"{unmarked}\n{ResolvedMarker}\n{ResolvedNote}\n\n"
            : $"{unmarked[..(newline + 1)]}{ResolvedMarker}\n{ResolvedNote}\n\n{unmarked[(newline + 1)..]}";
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

    private sealed record PullFile(string Filename, string Status, string? Patch, string? PreviousFilename);
}
