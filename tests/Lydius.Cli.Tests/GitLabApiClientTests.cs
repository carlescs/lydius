using System.Net;
using System.Text;
using Lydius.Cli.GitLab;

namespace Lydius.Cli.Tests;

public sealed class GitLabApiClientTests
{
    [Fact]
    public async Task Diff_discussions_are_posted_in_gitlabs_format()
    {
        var handler = new RecordingHandler(_ => Json("""{"id":"abc"}"""));
        using var http = Client(handler);

        await new GitLabApiClient(http).CreateDiscussionAsync(
            "group/repo", 12, "body", new DiffPosition("b", "s", "h", "old.cs", "new.cs", 7), TestContext.Current.CancellationToken);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("POST https://gitlab.example/api/v4/projects/group%2Frepo/merge_requests/12/discussions", $"{request.Method} {request.RequestUri}");
        Assert.Equal("gitlab-test-token", request.Headers.GetValues("PRIVATE-TOKEN").Single());
        Assert.Equal(body!.Length, request.Content!.Headers.ContentLength);
        Assert.Equal(
            """{"body":"body","position":{"base_sha":"b","start_sha":"s","head_sha":"h","old_path":"old.cs","new_path":"new.cs","new_line":7,"position_type":"text"}}""",
            body);
    }

    [Fact]
    public async Task Commit_statuses_name_the_pipeline()
    {
        var handler = new RecordingHandler(_ => Json("""{"id":1}"""));
        using var http = Client(handler);

        await new GitLabApiClient(http).SetCommitStatusAsync(
            "42", "abc", new CommitStatus("failed", "Lydius", new Uri("https://lydius.test/analyses/1"), "Quality gate failed", 555), TestContext.Current.CancellationToken);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/projects/42/statuses/abc", request.RequestUri!.AbsolutePath);
        Assert.Equal(
            """{"state":"failed","name":"Lydius","target_url":"https://lydius.test/analyses/1","description":"Quality gate failed","pipeline_id":555}""",
            body);
    }

    [Fact]
    public async Task Merge_requests_and_discussions_are_read_page_by_page()
    {
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath.EndsWith("/merge_requests/12", StringComparison.Ordinal)
            ? Json("""{"iid":12,"diff_refs":{"base_sha":"b","head_sha":"h","start_sha":"s"}}""")
            : request.RequestUri.Query.EndsWith("&page=1", StringComparison.Ordinal)
                ? Json("[" + string.Join(",", Enumerable.Range(1, 100).Select(i => "{\"id\":\"d" + i + "\",\"notes\":[]}")) + "]")
                : Json("""[{"id":"last","notes":[{"id":5,"body":"b","system":false,"resolvable":true,"resolved":true,"author":{"id":77,"username":"bot"}}]}]"""));
        using var http = Client(handler);
        var client = new GitLabApiClient(http);

        var mergeRequest = await client.GetMergeRequestAsync("42", 12, TestContext.Current.CancellationToken);
        var discussions = await client.ListDiscussionsAsync("42", 12, TestContext.Current.CancellationToken);

        Assert.Equal(new DiffRefs("b", "s", "h"), mergeRequest.DiffRefs);
        Assert.Equal(101, discussions.Count);
        Assert.Equal(new Note(5, "b", false, new GitLabUser(77, "bot"), true, true), discussions[^1].Notes.Single());
        Assert.Equal(
            ["/api/v4/projects/42/merge_requests/12/discussions?per_page=100&page=1", "/api/v4/projects/42/merge_requests/12/discussions?per_page=100&page=2"],
            handler.Requests.Skip(1).Select(r => r.Request.RequestUri!.PathAndQuery));
    }

    [Fact]
    public async Task Errors_carry_the_status_code()
    {
        using var http = Client(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("""{"message":"403 Forbidden"}"""),
        }));

        var ex = await Assert.ThrowsAsync<GitLabException>(() =>
            new GitLabApiClient(http).ResolveDiscussionAsync("42", 12, "abc", resolved: true, TestContext.Current.CancellationToken));

        Assert.Equal(403, ex.StatusCode);
        Assert.Contains("to PUT projects/42/merge_requests/12/discussions/abc.", ex.Message, StringComparison.Ordinal);
    }

    private static HttpClient Client(HttpMessageHandler handler)
    {
        var configured = GitLabApiClient.CreateHttpClient(new Uri("https://gitlab.example/api/v4"), "gitlab-test-token");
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
