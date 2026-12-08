using System.Net;
using Lydius.Cli.GitLab;
using Lydius.Cli.Reporting;
using static Lydius.Cli.Tests.RecordingHandler;

namespace Lydius.Cli.Tests;

public sealed class GitLabApiClientTests
{
    private static readonly Uri ApiUrl = new("https://gitlab.example/api/v4");

    [Fact]
    public async Task Diff_discussions_are_posted_with_the_merge_requests_diff_refs()
    {
        var handler = new RecordingHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/diffs", StringComparison.Ordinal))
            {
                return Json("""[{"old_path":"old.cs","new_path":"new.cs","diff":"@@ -0,0 +1 @@\n+x\n","deleted_file":false}]""");
            }

            return request.Method == HttpMethod.Get
                ? Json("""{"iid":12,"diff_refs":{"base_sha":"b","head_sha":"h1234567","start_sha":"s"}}""")
                : Json("{}");
        });
        using var http = handler.ClientLike(GitLabApiClient.CreateHttpClient(ApiUrl, "gitlab-test-token"));
        var client = new GitLabApiClient(http, "group/repo");

        var changes = await client.GetChangedLinesAsync("12", "h1234567", TestContext.Current.CancellationToken);
        await client.CreateLineThreadAsync("12", changes!, "new.cs", 1, "body", TestContext.Current.CancellationToken);

        Assert.Equal([1], changes!.Files["new.cs"].AddedLines);
        var (request, body) = handler.Requests[^1];
        Assert.Equal("POST https://gitlab.example/api/v4/projects/group%2Frepo/merge_requests/12/discussions", $"{request.Method} {request.RequestUri}");
        Assert.Equal("gitlab-test-token", request.Headers.GetValues("PRIVATE-TOKEN").Single());
        Assert.Equal(
            """{"body":"body","position":{"position_type":"text","base_sha":"b","start_sha":"s","head_sha":"h1234567","old_path":"old.cs","new_path":"new.cs","new_line":1}}""",
            body);
    }

    [Fact]
    public async Task Commit_statuses_name_the_pipeline()
    {
        var handler = new RecordingHandler(_ => Json("""{"id":1}"""));
        using var http = handler.ClientLike(GitLabApiClient.CreateHttpClient(ApiUrl, "t"));

        await new GitLabApiClient(http, "42").SetCommitStatusAsync(
            "abc", new CommitStatus("failed", "Lydius", new Uri("https://lydius.test/analyses/1"), "Quality gate failed", 555), TestContext.Current.CancellationToken);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/projects/42/statuses/abc", request.RequestUri!.AbsolutePath);
        Assert.Equal(
            """{"state":"failed","name":"Lydius","target_url":"https://lydius.test/analyses/1","description":"Quality gate failed","pipeline_id":555}""",
            body);
    }

    [Fact]
    public async Task Threads_are_diff_discussions_and_mine_are_the_tokens_users()
    {
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath.EndsWith("/user", StringComparison.Ordinal)
            ? Json("""{"id":77}""")
            : Json("""
                [{"id":"d1","notes":[{"id":1,"body":"mine","system":false,"type":"DiffNote","resolved":true,"author":{"id":77}}]},
                 {"id":"d2","notes":[{"id":2,"body":"theirs","system":false,"type":"DiffNote","author":{"id":5}}]},
                 {"id":"d3","notes":[{"id":3,"body":"general","system":false,"type":null,"author":{"id":77}}]}]
                """));
        using var http = handler.ClientLike(GitLabApiClient.CreateHttpClient(ApiUrl, "t"));

        var threads = await new GitLabApiClient(http, "42").ListLineThreadsAsync("12", TestContext.Current.CancellationToken);

        Assert.Equal([new HostThread("d1", true, "mine", true), new HostThread("d2", false, "theirs", false)], threads);
    }

    [Fact]
    public async Task Replies_are_notes_on_the_discussion()
    {
        var handler = new RecordingHandler(_ => Json("{}"));
        using var http = handler.ClientLike(GitLabApiClient.CreateHttpClient(ApiUrl, "t"));

        await new GitLabApiClient(http, "42").ReplyToThreadAsync("12", new HostThread("d1", true, "", false), "fixed", TestContext.Current.CancellationToken);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("POST /api/v4/projects/42/merge_requests/12/discussions/d1/notes", $"{request.Method} {request.RequestUri!.AbsolutePath}");
        Assert.Equal("""{"body":"fixed"}""", body);
    }

    [Fact]
    public async Task Errors_carry_the_status_code()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("""{"message":"403 Forbidden"}""") });
        using var http = handler.ClientLike(GitLabApiClient.CreateHttpClient(ApiUrl, "t"));

        var ex = await Assert.ThrowsAsync<CodeHostException>(() =>
            new GitLabApiClient(http, "42").SetThreadResolvedAsync("12", new HostThread("abc", true, "", false), resolved: true, TestContext.Current.CancellationToken));

        Assert.Equal(403, ex.StatusCode);
        Assert.Contains("to PUT projects/42/merge_requests/12/discussions/abc.", ex.Message, StringComparison.Ordinal);
    }
}
