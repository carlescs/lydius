using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lydius.Cli.GitLab;

/// <summary>GitLab REST API v4 over HTTP, authenticated with a project or personal access token (<c>PRIVATE-TOKEN</c>).</summary>
internal sealed class GitLabApiClient(HttpClient http) : IGitLabClient
{
    private const int PageSize = 100;
    private const int MaxPages = 30;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Task<GitLabUser> GetCurrentUserAsync(CancellationToken ct) => SendAsync<GitLabUser>(HttpMethod.Get, "user", null, ct);

    public Task SetCommitStatusAsync(string project, string sha, CommitStatus status, CancellationToken ct) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Project(project)}/statuses/{Uri.EscapeDataString(sha)}", status, ct);

    public Task<MergeRequest> GetMergeRequestAsync(string project, int iid, CancellationToken ct) =>
        SendAsync<MergeRequest>(HttpMethod.Get, $"{Project(project)}/merge_requests/{iid}", null, ct);

    public Task<IReadOnlyList<MergeRequestDiff>> ListDiffsAsync(string project, int iid, CancellationToken ct) =>
        ListAsync<MergeRequestDiff>($"{Project(project)}/merge_requests/{iid}/diffs", ct);

    public Task<IReadOnlyList<Note>> ListNotesAsync(string project, int iid, CancellationToken ct) =>
        ListAsync<Note>($"{Project(project)}/merge_requests/{iid}/notes?sort=asc&order_by=created_at", ct);

    public Task CreateNoteAsync(string project, int iid, string body, CancellationToken ct) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Project(project)}/merge_requests/{iid}/notes", new { body }, ct);

    public Task UpdateNoteAsync(string project, int iid, long noteId, string body, CancellationToken ct) =>
        SendAsync<JsonElement>(HttpMethod.Put, $"{Project(project)}/merge_requests/{iid}/notes/{noteId}", new { body }, ct);

    public Task<IReadOnlyList<Discussion>> ListDiscussionsAsync(string project, int iid, CancellationToken ct) =>
        ListAsync<Discussion>($"{Project(project)}/merge_requests/{iid}/discussions", ct);

    public Task CreateDiscussionAsync(string project, int iid, string body, DiffPosition position, CancellationToken ct) =>
        SendAsync<JsonElement>(HttpMethod.Post, $"{Project(project)}/merge_requests/{iid}/discussions", new { body, position }, ct);

    public Task ResolveDiscussionAsync(string project, int iid, string discussionId, bool resolved, CancellationToken ct) =>
        SendAsync<JsonElement>(
            HttpMethod.Put,
            $"{Project(project)}/merge_requests/{iid}/discussions/{Uri.EscapeDataString(discussionId)}?resolved={(resolved ? "true" : "false")}",
            null,
            ct);

    /// <summary>A project path for the URL: its numeric ID, or its full path (<c>group/name</c>) escaped.</summary>
    private static string Project(string project) => "projects/" + Uri.EscapeDataString(project);

    private async Task<IReadOnlyList<T>> ListAsync<T>(string path, CancellationToken ct)
    {
        var items = new List<T>();
        var separator = path.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        for (var page = 1; page <= MaxPages; page++)
        {
            var batch = await SendAsync<List<T>>(HttpMethod.Get, $"{path}{separator}per_page={PageSize}&page={page}", null, ct);
            items.AddRange(batch);
            if (batch.Count < PageSize)
            {
                break;
            }
        }

        return items;
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            // Buffered, so the request has a Content-Length, as some proxies in front of self-managed GitLab need.
            request.Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), Json), System.Text.Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new GitLabException(null, $"Could not reach GitLab at {http.BaseAddress}: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new GitLabException(null, $"GitLab did not answer {method} {path.Split('?')[0]} in time.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(ct);
                detail = detail.Length > 300 ? detail[..300] + "…" : detail;
                throw new GitLabException(
                    (int)response.StatusCode,
                    $"GitLab answered {(int)response.StatusCode} {response.ReasonPhrase} to {method} {path.Split('?')[0]}. {detail}".TrimEnd());
            }

            return await response.Content.ReadFromJsonAsync<T>(Json, ct)
                ?? throw new GitLabException((int)response.StatusCode, $"GitLab sent an empty response to {method} {path.Split('?')[0]}.");
        }
    }

    /// <param name="apiUrl">The v4 API root, e.g. <c>https://gitlab.com/api/v4</c> (<c>CI_API_V4_URL</c>).</param>
    public static HttpClient CreateHttpClient(Uri apiUrl, string token)
    {
        var baseAddress = apiUrl.AbsoluteUri.EndsWith('/') ? apiUrl : new Uri(apiUrl.AbsoluteUri + "/");
        var http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"lydius-cli/{typeof(GitLabApiClient).Assembly.GetName().Version?.ToString(3)}");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        http.DefaultRequestHeaders.Add("PRIVATE-TOKEN", token);
        return http;
    }
}
