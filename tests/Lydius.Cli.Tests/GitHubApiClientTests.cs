using System.Net;
using System.Text;
using Lydius.Cli.GitHub;

namespace Lydius.Cli.Tests;

public sealed class GitHubApiClientTests
{
    [Fact]
    public async Task Check_runs_are_posted_in_githubs_format()
    {
        var handler = new RecordingHandler(_ => Json("""{"id":99}"""));
        using var http = Client(handler);
        var client = new GitHubApiClient(http);

        var id = await client.CreateCheckRunAsync(
            "owner/repo",
            new CheckRun("Lydius", "abc", "completed", "failure", DetailsUrl: null, "an-id",
                new CheckRunOutput("t", "s", [new CheckRunAnnotation("a.cs", 3, 4, "warning", "m", "r")])),
            TestContext.Current.CancellationToken);

        Assert.Equal(99, id);
        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("POST https://ghe.example/api/v3/repos/owner/repo/check-runs", $"{request.Method} {request.RequestUri}");
        Assert.Equal("Bearer ghs_test", request.Headers.Authorization?.ToString());
        Assert.Equal("2022-11-28", request.Headers.GetValues("X-GitHub-Api-Version").Single());
        Assert.Equal(body!.Length, request.Content!.Headers.ContentLength);
        Assert.Contains("application/vnd.github+json", request.Headers.Accept.ToString(), StringComparison.Ordinal);
        Assert.Equal(
            """{"name":"Lydius","head_sha":"abc","status":"completed","conclusion":"failure","external_id":"an-id","output":{"title":"t","summary":"s","annotations":[{"path":"a.cs","start_line":3,"end_line":4,"annotation_level":"warning","message":"m","title":"r"}]}}""",
            body);
    }

    [Fact]
    public async Task Comments_are_read_page_by_page()
    {
        var handler = new RecordingHandler(request =>
            request.RequestUri!.Query.EndsWith("&page=1", StringComparison.Ordinal)
                ? Json("[" + string.Join(",", Enumerable.Range(1, 100).Select(i => "{\"id\":" + i + ",\"body\":\"b\",\"user\":{\"login\":\"u\",\"type\":\"User\"}}")) + "]")
                : Json("""[{"id":101,"body":"last","user":{"login":"github-actions[bot]","type":"Bot"}}]"""));
        using var http = Client(handler);

        var comments = await new GitHubApiClient(http).ListCommentsAsync("owner/repo", 7, TestContext.Current.CancellationToken);

        Assert.Equal(101, comments.Count);
        Assert.True(comments[^1].User!.IsBot);
        Assert.Equal(
            ["/api/v3/repos/owner/repo/issues/7/comments?per_page=100&page=1", "/api/v3/repos/owner/repo/issues/7/comments?per_page=100&page=2"],
            handler.Requests.Select(r => r.Request.RequestUri!.PathAndQuery));
    }

    [Fact]
    public async Task Errors_carry_the_status_code()
    {
        using var http = Client(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("""{"message":"Resource not accessible by integration"}"""),
        }));

        var ex = await Assert.ThrowsAsync<GitHubException>(() =>
            new GitHubApiClient(http).UpdateCommentAsync("owner/repo", 5, "x", TestContext.Current.CancellationToken));

        Assert.Equal(403, ex.StatusCode);
        Assert.Contains("Resource not accessible by integration", ex.Message, StringComparison.Ordinal);
    }

    private static HttpClient Client(HttpMessageHandler handler)
    {
        var configured = GitHubApiClient.CreateHttpClient(new Uri("https://ghe.example/api/v3"), "ghs_test");
        var http = new HttpClient(handler) { BaseAddress = configured.BaseAddress };
        foreach (var header in configured.DefaultRequestHeaders)
        {
            http.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        }

        configured.Dispose();
        return http;
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request, body));
            return respond(request);
        }
    }
}
