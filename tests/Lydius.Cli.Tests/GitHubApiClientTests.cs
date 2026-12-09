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
        Assert.Equal(GitHubApiClient.MarkResolved("<!-- marker -->\ntext", resolved: true, pending: true), patched);
    }

    [Fact]
    public async Task Threads_are_resolved_over_graphql_and_replies_go_to_the_first_comment()
    {
        var graphQlCalls = 0; // the threads query comes first, then the mutation
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/graphql" when graphQlCalls++ == 0 => Json("""
                {"data":{"repository":{"pullRequest":{"reviewThreads":{"pageInfo":{"hasNextPage":false,"endCursor":null},"nodes":[
                  {"id":"PRRT_a","isResolved":true,"comments":{"nodes":[{"databaseId":55}]}},
                  {"id":"PRRT_b","isResolved":false,"comments":{"nodes":[{"databaseId":56}]}}]}}}}}
                """),
            "/api/graphql" => Json("""{"data":{"resolveReviewThread":{"thread":{"id":"PRRT_b"}}}}"""),
            "/api/v3/user" => new HttpResponseMessage(HttpStatusCode.Forbidden),
            var path when path.EndsWith("/comments", StringComparison.Ordinal) => Json("""
                [{"id":55,"body":"first","user":{"login":"github-actions[bot]"}},
                 {"id":56,"body":"second","user":{"login":"github-actions[bot]"}},
                 {"id":57,"body":"no thread","user":{"login":"someone"}},
                 {"id":58,"body":"a reply","user":{"login":"github-actions[bot]"},"in_reply_to_id":56}]
                """),
            _ => Json("{}"),
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://ghe.example/api/v3"), "t"));
        var client = new GitHubApiClient(http, "owner/repo");

        var threads = await client.ListLineThreadsAsync("7", TestContext.Current.CancellationToken);
        await client.ReplyToThreadAsync("7", threads[1], "fixed", TestContext.Current.CancellationToken);
        await client.SetThreadResolvedAsync("7", threads[1], resolved: true, TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                new HostThread("PRRT_a", true, "first", Resolved: true, "55"),
                new HostThread("PRRT_b", true, "second", Resolved: false, "56"),
                new HostThread("57", false, "no thread", Resolved: false, "57"),
            ],
            threads);
        var graphQlQuery = handler.Requests.Single(r => r.Body?.Contains("reviewThreads", StringComparison.Ordinal) == true).Body!;
        Assert.Contains("\"variables\":{\"owner\":\"owner\",\"name\":\"repo\",\"number\":7}", graphQlQuery, StringComparison.Ordinal);
        Assert.Equal(
            ["POST /api/v3/repos/owner/repo/pulls/7/comments/56/replies", "POST /api/graphql", "PATCH /api/v3/repos/owner/repo/pulls/comments/56"],
            Enumerable.Range(handler.Requests.Count - 3, 3).Select(handler.Line));
        Assert.Equal("""{"body":"fixed"}""", handler.Requests[^3].Body);
        Assert.Contains("resolveReviewThread", handler.Requests[^2].Body, StringComparison.Ordinal);
        Assert.Contains("\"variables\":{\"id\":\"PRRT_b\"}", handler.Requests[^2].Body, StringComparison.Ordinal);
        var patched = System.Text.Json.JsonElement.Parse(handler.Requests[^1].Body!).GetProperty("body").GetString();
        Assert.Equal(GitHubApiClient.MarkResolved("second", resolved: true), patched);
        Assert.Null(client.ThreadStateFailure);
    }

    [Fact]
    public async Task Without_graphql_threads_fall_back_to_the_fixed_mark()
    {
        var marked = GitHubApiClient.MarkResolved("<!-- m -->\ntext", resolved: true);
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/graphql" => Json("""{"errors":[{"type":"FORBIDDEN","message":"Resource not accessible by integration"}]}"""),
            "/user" => new HttpResponseMessage(HttpStatusCode.Forbidden),
            _ => Json("[{\"id\":55,\"body\":" + System.Text.Json.JsonSerializer.Serialize(marked) + ",\"user\":{\"login\":\"github-actions[bot]\"}}]"),
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));
        var client = new GitHubApiClient(http, "owner/repo");

        var thread = Assert.Single(await client.ListLineThreadsAsync("7", TestContext.Current.CancellationToken));
        await client.SetThreadResolvedAsync("7", thread, resolved: false, TestContext.Current.CancellationToken);

        Assert.Equal(new HostThread("55", true, marked, Resolved: true, "55"), thread);
        Assert.Single(handler.Requests, r => r.Request.RequestUri!.AbsolutePath == "/graphql");
        Assert.Equal("PATCH /repos/owner/repo/pulls/comments/55", handler.Line(handler.Requests.Count - 1));
        Assert.Contains("Resource not accessible by integration", client.ThreadStateFailure, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_thread_github_would_not_resolve_is_marked_pending_and_resolved_by_a_later_scan()
    {
        var refused = true;
        var pending = GitHubApiClient.MarkResolved("<!-- m -->\ntext", resolved: true, pending: true);
        RecordingHandler handler = null!; // records each body before it answers, so the answer can read it
        handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/graphql" when handler.Requests[^1].Body!.Contains("reviewThreads", StringComparison.Ordinal) => Json("""
                {"data":{"repository":{"pullRequest":{"reviewThreads":{"pageInfo":{"hasNextPage":false,"endCursor":null},"nodes":[
                  {"id":"PRRT_a","isResolved":false,"comments":{"nodes":[{"databaseId":55}]}},
                  {"id":"PRRT_b","isResolved":false,"comments":{"nodes":[{"databaseId":56}]}}]}}}}}
                """),
            "/graphql" when refused => Json("""{"errors":[{"type":"FORBIDDEN","message":"Resource not accessible by integration"}]}"""),
            "/graphql" => Json("""{"data":{"resolveReviewThread":{"thread":{"id":"PRRT_a"}}}}"""),
            "/user" => new HttpResponseMessage(HttpStatusCode.Forbidden),
            _ => Json("[{\"id\":55,\"body\":" + System.Text.Json.JsonSerializer.Serialize(pending) + ",\"user\":{\"login\":\"github-actions[bot]\"}},"
                + "{\"id\":56,\"body\":\"<!-- m -->\\ntext\",\"user\":{\"login\":\"github-actions[bot]\"}}]"),
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));

        // This scan cannot resolve the thread: the comment gets the pending mark.
        var first = new GitHubApiClient(http, "owner/repo");
        var threads = await first.ListLineThreadsAsync("7", TestContext.Current.CancellationToken);
        await first.SetThreadResolvedAsync("7", threads[1], resolved: true, TestContext.Current.CancellationToken);
        var patched = System.Text.Json.JsonElement.Parse(handler.Requests[^1].Body!).GetProperty("body").GetString();
        Assert.Equal(GitHubApiClient.MarkResolved("<!-- m -->\ntext", resolved: true, pending: true), patched);
        Assert.NotNull(first.ThreadStateFailure);

        // A later scan finds the pending thread still open: answered, but not resolved.
        Assert.Equal(new HostThread("PRRT_a", true, pending, Resolved: false, "55", Answered: true), threads[0]);
        refused = false;
        var later = new GitHubApiClient(http, "owner/repo");
        var thread = (await later.ListLineThreadsAsync("7", TestContext.Current.CancellationToken))[0];
        await later.SetThreadResolvedAsync("7", thread, resolved: true, TestContext.Current.CancellationToken);

        Assert.Contains("resolveReviewThread", handler.Requests[^2].Body, StringComparison.Ordinal);
        patched = System.Text.Json.JsonElement.Parse(handler.Requests[^1].Body!).GetProperty("body").GetString();
        Assert.Equal(GitHubApiClient.MarkResolved("<!-- m -->\ntext", resolved: true), patched);
        Assert.Null(later.ThreadStateFailure);
    }

    [Fact]
    public async Task A_thread_a_person_reopened_after_the_cli_resolved_it_stays_open()
    {
        var marked = GitHubApiClient.MarkResolved("<!-- m -->\ntext", resolved: true);
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/graphql" => Json("""
                {"data":{"repository":{"pullRequest":{"reviewThreads":{"pageInfo":{"hasNextPage":false,"endCursor":null},"nodes":[
                  {"id":"PRRT_a","isResolved":false,"comments":{"nodes":[{"databaseId":55}]}}]}}}}}
                """),
            "/user" => new HttpResponseMessage(HttpStatusCode.Forbidden),
            _ => Json("[{\"id\":55,\"body\":" + System.Text.Json.JsonSerializer.Serialize(marked) + ",\"user\":{\"login\":\"github-actions[bot]\"}}]"),
        });
        using var http = handler.ClientLike(GitHubApiClient.CreateHttpClient(new Uri("https://api.github.com"), "t"));

        var thread = Assert.Single(await new GitHubApiClient(http, "owner/repo").ListLineThreadsAsync("7", TestContext.Current.CancellationToken));

        Assert.Equal(new HostThread("PRRT_a", true, marked, Resolved: true, "55"), thread);
    }

    [Fact]
    public void Marking_fixed_and_reopening_round_trips()
    {
        const string body = "<!-- lydius:finding:ab -->\n🟠 **High**\n\nmessage\n";

        var resolved = GitHubApiClient.MarkResolved(body, resolved: true);

        Assert.StartsWith("<!-- lydius:finding:ab -->\n" + GitHubApiClient.ResolvedMarker + "\n", resolved, StringComparison.Ordinal);
        Assert.Equal(resolved, GitHubApiClient.MarkResolved(resolved, resolved: true));
        Assert.Equal(body, GitHubApiClient.MarkResolved(resolved, resolved: false));

        var pending = GitHubApiClient.MarkResolved(body, resolved: true, pending: true);
        Assert.StartsWith("<!-- lydius:finding:ab -->\n" + GitHubApiClient.PendingMarker + "\n", pending, StringComparison.Ordinal);
        Assert.DoesNotContain(GitHubApiClient.ResolvedMarker, pending, StringComparison.Ordinal);
        Assert.Equal(resolved, GitHubApiClient.MarkResolved(pending, resolved: true));
        Assert.Equal(body, GitHubApiClient.MarkResolved(pending, resolved: false));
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
