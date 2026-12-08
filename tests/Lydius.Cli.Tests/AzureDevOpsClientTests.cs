using Lydius.Cli.AzureDevOps;
using Lydius.Cli.Reporting;
using static Lydius.Cli.Tests.RecordingHandler;

namespace Lydius.Cli.Tests;

public sealed class AzureDevOpsClientTests
{
    private const string Repo = "/acme/My%20Shop/_apis/git/repositories/repo-guid";

    [Fact]
    public async Task Pull_request_statuses_and_commit_statuses()
    {
        var handler = new RecordingHandler(_ => Json("{}"));
        var client = Client(handler);
        var status = new GitStatus("failed", "Quality gate failed", new Uri("https://lydius.test/analyses/1"), "lydius");

        await client.SetStatusAsync("abc", "31", status, TestContext.Current.CancellationToken);
        await client.SetStatusAsync("abc", null, status, TestContext.Current.CancellationToken);

        Assert.Equal($"POST {Repo}/pullRequests/31/statuses?api-version=7.1", handler.Line(0));
        Assert.Equal($"POST {Repo}/commits/abc/statuses?api-version=7.1", handler.Line(1));
        Assert.Equal(
            """{"state":"failed","description":"Quality gate failed","targetUrl":"https://lydius.test/analyses/1","context":{"name":"lydius","genre":"code-analysis"}}""",
            handler.Requests[0].Body);
        Assert.Equal("Bearer ado-test-token", handler.Requests[0].Request.Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task Threads_split_into_general_comments_and_line_threads_and_mine_are_the_build_services()
    {
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath.EndsWith("/connectionData", StringComparison.Ordinal)
            ? Json("""{"authenticatedUser":{"id":"build-service"}}""")
            : Json("""
                {"value":[
                  {"id":1,"status":"active","isDeleted":false,"threadContext":null,"comments":[{"id":1,"content":"summary","commentType":"text","author":{"id":"build-service"}}]},
                  {"id":2,"status":"fixed","isDeleted":false,"threadContext":{"filePath":"/a.cs"},"comments":[{"id":1,"content":"line","commentType":"text","author":{"id":"BUILD-SERVICE"}}]},
                  {"id":3,"status":"active","isDeleted":false,"threadContext":null,"comments":[{"id":1,"content":"vote","commentType":"system","author":{"id":"x"}}]},
                  {"id":4,"status":"active","isDeleted":true,"threadContext":null,"comments":[{"id":1,"content":"gone","commentType":1,"author":{"id":"x"}}]}
                ]}
                """));
        var client = Client(handler);

        var comments = await client.ListCommentsAsync("31", TestContext.Current.CancellationToken);
        var threads = await client.ListLineThreadsAsync("31", TestContext.Current.CancellationToken);

        Assert.Equal([new HostComment("1", true, "summary", "1")], comments);
        Assert.Equal([new HostThread("2", true, "line", Resolved: true, "1")], threads);
        Assert.Equal("GET /acme/_apis/connectionData", handler.Line(1));
    }

    [Fact]
    public async Task Changed_lines_come_from_the_latest_iteration_and_its_file_diffs()
    {
        var handler = new RecordingHandler(request => request.RequestUri!.AbsolutePath switch
        {
            var p when p.EndsWith("/iterations", StringComparison.Ordinal) => Json("""
                {"value":[{"id":1,"sourceRefCommit":{"commitId":"old0000"},"commonRefCommit":{"commitId":"base000"}},
                          {"id":2,"sourceRefCommit":{"commitId":"head0001"},"commonRefCommit":{"commitId":"base000"}}]}
                """),
            var p when p.EndsWith("/changes", StringComparison.Ordinal) => Json("""
                {"changeEntries":[{"changeType":"edit","item":{"path":"/src/A.cs","gitObjectType":"blob"}},
                                  {"changeType":"delete","item":{"path":"/gone.cs"}},
                                  {"changeType":"edit, rename","item":{"path":"/src/B.cs"},"sourceServerItem":"/src/Old.cs"}]}
                """),
            _ => Json("""
                [{"path":"/src/A.cs","lineDiffBlocks":[{"changeType":"edit","modifiedLineNumberStart":3,"modifiedLinesCount":2},{"changeType":"delete","modifiedLineNumberStart":9,"modifiedLinesCount":0}]},
                 {"path":"/src/B.cs","originalPath":"/src/Old.cs","lineDiffBlocks":[{"changeType":1,"modifiedLineNumberStart":1,"modifiedLinesCount":1}]}]
                """),
        });
        var client = Client(handler);

        var changes = await client.GetChangedLinesAsync("31", "head0001", TestContext.Current.CancellationToken);
        await client.CreateLineThreadAsync("31", changes!, "src/A.cs", 4, "body", TestContext.Current.CancellationToken);

        Assert.Equal([3, 4], changes!.Files["src/A.cs"].AddedLines.Order());
        Assert.Equal("src/Old.cs", changes.Files["src/B.cs"].OldPath);
        Assert.Equal([1], changes.Files["src/B.cs"].AddedLines);
        Assert.Equal($"POST {Repo}/filediffs?api-version=7.1", handler.Line(2));
        Assert.Equal(
            """{"baseVersionCommit":"base000","targetVersionCommit":"head0001","fileDiffParams":[{"path":"/src/A.cs","originalPath":"/src/A.cs"},{"path":"/src/B.cs","originalPath":"/src/Old.cs"}]}""",
            handler.Requests[2].Body);
        Assert.Equal(
            """{"comments":[{"parentCommentId":0,"content":"body","commentType":1}],"status":1,"threadContext":{"filePath":"/src/A.cs","rightFileStart":{"line":4,"offset":1},"rightFileEnd":{"line":4,"offset":1}},"pullRequestThreadContext":{"iterationContext":{"firstComparingIteration":1,"secondComparingIteration":2}}}""",
            handler.Requests[3].Body);
    }

    [Fact]
    public async Task No_changed_lines_when_the_pull_request_moved_on()
    {
        var handler = new RecordingHandler(_ => Json("""{"value":[{"id":1,"sourceRefCommit":{"commitId":"other00"},"commonRefCommit":{"commitId":"base000"}}]}"""));

        Assert.Null(await Client(handler).GetChangedLinesAsync("31", "head0001", TestContext.Current.CancellationToken));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Resolving_sets_the_thread_status_and_summaries_update_their_comment()
    {
        var handler = new RecordingHandler(_ => Json("{}"));
        var client = Client(handler);

        await client.SetThreadResolvedAsync("31", new HostThread("8", true, "b", false, "1"), resolved: true, TestContext.Current.CancellationToken);
        await client.UpdateCommentAsync("31", new HostComment("1", true, "old", "9"), "new", TestContext.Current.CancellationToken);

        Assert.Equal(($"PATCH {Repo}/pullRequests/31/threads/8?api-version=7.1", """{"status":2}"""), (handler.Line(0), handler.Requests[0].Body));
        Assert.Equal(($"PATCH {Repo}/pullRequests/31/threads/9/comments/1?api-version=7.1", """{"content":"new"}"""), (handler.Line(1), handler.Requests[1].Body));
    }

    [Fact]
    public async Task Replies_are_text_comments_under_the_threads_first_comment()
    {
        var handler = new RecordingHandler(_ => Json("{}"));

        await Client(handler).ReplyToThreadAsync("31", new HostThread("8", true, "b", false, "1"), "fixed", TestContext.Current.CancellationToken);

        Assert.Equal(
            ($"POST {Repo}/pullRequests/31/threads/8/comments?api-version=7.1", """{"parentCommentId":1,"content":"fixed","commentType":1}"""),
            (handler.Line(0), handler.Requests[0].Body));
    }

    private static AzureDevOpsClient Client(RecordingHandler handler) =>
        new(handler.ClientLike(AzureDevOpsClient.CreateHttpClient(new Uri("https://dev.azure.com/acme/"), "ado-test-token")), "My Shop", "repo-guid");
}
