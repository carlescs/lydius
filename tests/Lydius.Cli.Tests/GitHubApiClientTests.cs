using System.Net;
using Lydius.Cli.GitHub;
using Lydius.Cli.Reporting;
using static Lydius.Cli.Tests.RecordingHandler;

namespace Lydius.Cli.Tests;

public sealed class GitHubApiClientTests
{
    [Fact]
    public async Task Check_runs_are_posted_in_githubs_format()
    {
        var handler = new RecordingHandler(_ => Json("""{"id":99}"""));
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://ghe.example/api/v3"), "ghs_test"));

        var id = await new GitHubApiClient(http, "owner/repo").CreateCheckRunAsync(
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
    public async Task Comments_are_read_page_by_page_and_the_actions_bots_are_mine_when_user_is_forbidden()
    {
        var handler = new RecordingHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/user", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            return request.RequestUri.Query.EndsWith("&page=1", StringComparison.Ordinal)
                ? Json("[" + string.Join(",", Enumerable.Range(1, 100).Select(i => "{\"id\":" + i + ",\"body\":\"b\",\"user\":{\"login\":\"u\"}}")) + "]")
                : Json("""[{"id":101,"body":"last","user":{"login":"github-actions[bot]"}}]""");
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://ghe.example/api/v3"), "ghs_test"));

        var comments = await new GitHubApiClient(http, "owner/repo").ListCommentsAsync("7", TestContext.Current.CancellationToken);

        Assert.Equal(101, comments.Count);
        Assert.Equal(new HostComment("101", Mine: true, "last"), comments[^1]);
        Assert.False(comments[0].Mine);
        Assert.Equal(
            ["GET /api/v3/repos/owner/repo/issues/7/comments?per_page=100&page=1", "GET /api/v3/repos/owner/repo/issues/7/comments?per_page=100&page=2", "GET /api/v3/user"],
            Enumerable.Range(0, 3).Select(handler.Line));
    }

    [Fact]
    public async Task Changed_lines_come_from_the_pull_requests_files()
    {
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath.EndsWith("/files", StringComparison.Ordinal)
            ? Json("""
                [{"filename":"src/New.cs","status":"renamed","previous_filename":"src/Old.cs","patch":"@@ -1,2 +1,3 @@\n a\n+b\n c"},
                 {"filename":"gone.cs","status":"removed","patch":"@@ -1 +0,0 @@\n-x"}]
                """)
            : Json("""{"head":{"sha":"abc1234def"}}"""));
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));
        var client = new GitHubApiClient(http, "owner/repo");

        var changes = await client.GetChangedLinesAsync("7", "abc1234", TestContext.Current.CancellationToken);
        var movedOn = await client.GetChangedLinesAsync("7", "fff0000", TestContext.Current.CancellationToken);

        Assert.Equal("abc1234def", changes!.HeadSha);
        var file = Assert.Single(changes.Files);
        Assert.Equal(("src/New.cs", "src/Old.cs"), (file.Key, file.Value.OldPath));
        Assert.Equal([2], file.Value.AddedLines);
        Assert.Null(movedOn);
    }

    [Fact]
    public async Task Review_comments_are_posted_on_the_right_side_and_resolved_by_marking_them_fixed()
    {
        var handler = new RecordingHandler(_ => Json("{}"));
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));
        var client = new GitHubApiClient(http, "owner/repo");
        var changes = new ChangedLines("abc", new Dictionary<string, ChangedFile>());

        await client.CreateLineThreadAsync("7", changes, "src/A.cs", 4, "body", TestContext.Current.CancellationToken);
        await client.SetThreadResolvedAsync("7", new HostThread("55", true, "<!-- marker -->\ntext", false, "55"), resolved: true, TestContext.Current.CancellationToken);

        Assert.Equal("POST /repos/owner/repo/pulls/7/comments", handler.Line(0));
        Assert.Equal("""{"body":"body","commit_id":"abc","path":"src/A.cs","line":4,"side":"RIGHT"}""", handler.Requests[0].Body);
        Assert.Equal("PATCH /repos/owner/repo/pulls/comments/55", handler.Line(1));
        var patched = System.Text.Json.JsonElement.Parse(handler.Requests[1].Body!).GetProperty("body").GetString();
        Assert.Equal(GitHubApiClient.MarkResolved("<!-- marker -->\ntext", resolved: true), patched);
    }

    [Fact]
    public void Marking_fixed_and_reopening_round_trips()
    {
        const string body = "<!-- lydius:finding:ab -->\n🟠 **High**\n\nmessage\n";

        var resolved = GitHubApiClient.MarkResolved(body, resolved: true);

        Assert.StartsWith("<!-- lydius:finding:ab -->\n" + GitHubApiClient.ResolvedMarker + "\n", resolved, StringComparison.Ordinal);
        Assert.Equal(resolved, GitHubApiClient.MarkResolved(resolved, resolved: true));
        Assert.Equal(body, GitHubApiClient.MarkResolved(resolved, resolved: false));
    }

    [Fact]
    public async Task Errors_carry_the_status_code()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("""{"message":"Resource not accessible by integration"}"""),
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));

        var ex = await Assert.ThrowsAsync<CodeHostException>(() =>
            new GitHubApiClient(http, "owner/repo").UpdateCommentAsync("7", new HostComment("5", true, "x"), "y", TestContext.Current.CancellationToken));

        Assert.Equal(403, ex.StatusCode);
        Assert.Contains("Resource not accessible by integration", ex.Message, StringComparison.Ordinal);
    }
}
