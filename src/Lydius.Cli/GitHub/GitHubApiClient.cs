using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lydius.Cli.GitHub;

/// <summary>GitHub REST API over HTTP, authenticated with a token (in Actions, <c>GITHUB_TOKEN</c>).</summary>
internal sealed class GitHubApiClient(HttpClient http) : IGitHubClient
{
    private const int PageSize = 100;
    private const int MaxPages = 30;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<long> CreateCheckRunAsync(string repository, CheckRun run, CancellationToken ct)
    {
        var created = await SendAsync<IdOnly>(HttpMethod.Post, $"repos/{repository}/check-runs", run, ct);
        return created.Id;
    }

    public Task UpdateCheckRunAsync(string repository, long checkRunId, CheckRunOutput output, CancellationToken ct) =>
        SendAsync<IdOnly>(HttpMethod.Patch, $"repos/{repository}/check-runs/{checkRunId}", new { output }, ct);

    public async Task<IReadOnlyList<IssueComment>> ListCommentsAsync(string repository, int issueNumber, CancellationToken ct)
    {
        var comments = new List<IssueComment>();
        for (var page = 1; page <= MaxPages; page++)
        {
            var batch = await SendAsync<List<IssueComment>>(
                HttpMethod.Get, $"repos/{repository}/issues/{issueNumber}/comments?per_page={PageSize}&page={page}", body: null, ct);
            comments.AddRange(batch);
            if (batch.Count < PageSize)
            {
                break;
            }
        }

        return comments;
    }

    public Task CreateCommentAsync(string repository, int issueNumber, string body, CancellationToken ct) =>
        SendAsync<IdOnly>(HttpMethod.Post, $"repos/{repository}/issues/{issueNumber}/comments", new { body }, ct);

    public Task UpdateCommentAsync(string repository, long commentId, string body, CancellationToken ct) =>
        SendAsync<IdOnly>(HttpMethod.Patch, $"repos/{repository}/issues/comments/{commentId}", new { body }, ct);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            // Buffered, so the request has a Content-Length: some proxies in front of GitHub Enterprise reject chunked bodies.
            request.Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), Json), System.Text.Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new GitHubException(null, $"Could not reach GitHub at {http.BaseAddress}: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new GitHubException(null, $"GitHub did not answer {method} {path} in time.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(ct);
                detail = detail.Length > 300 ? detail[..300] + "…" : detail;
                throw new GitHubException(
                    (int)response.StatusCode,
                    $"GitHub answered {(int)response.StatusCode} {response.ReasonPhrase} to {method} {path.Split('?')[0]}. {detail}".TrimEnd());
            }

            return await response.Content.ReadFromJsonAsync<T>(Json, ct)
                ?? throw new GitHubException((int)response.StatusCode, $"GitHub sent an empty response to {method} {path}.");
        }
    }

    public static HttpClient CreateHttpClient(Uri apiUrl, string token)
    {
        var baseAddress = apiUrl.AbsoluteUri.EndsWith('/') ? apiUrl : new Uri(apiUrl.AbsoluteUri + "/");
        var http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"lydius-cli/{typeof(GitHubApiClient).Assembly.GetName().Version?.ToString(3)}");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private sealed record IdOnly(long Id);
}
