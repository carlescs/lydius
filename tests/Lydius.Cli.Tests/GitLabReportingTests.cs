using System.CommandLine;
using Lydius.Cli.GitLab;
using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> in GitLab CI: the commit status and the merge request's comments.</summary>
public sealed class GitLabReportingTests
{
    private const string HeadSha = FakeMergeRequestHost.HeadSha;
    private static readonly string NuGetApp = TestPaths.Fixture("sca", "nuget-app");

    private readonly FakeLydiusServer server = new();

    [Fact]
    public async Task Merge_request_pipelines_send_the_request_set_a_status_and_comment()
    {
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(MergeRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        var upload = Assert.Single(server.Uploads);
        Assert.Equal(("feature/x", HeadSha, new MergeRequestRef("12", "develop")), (upload.Branch, upload.CommitSha, upload.MergeRequest));
        Assert.Equal(
            new GitLabContext("42", new Uri("https://gitlab.example/api/v4"), "gitlab-test-token", 12, 555, TestPaths.Fixture()),
            Assert.Single(server.GitLab.Connections));

        var (sha, status) = Assert.Single(server.GitLab.Statuses);
        Assert.Equal(
            (HeadSha, "failed", "Lydius", new Uri("https://lydius.test/analyses/1"), 555L),
            (sha, status.State, status.Name, status.TargetUrl, status.PipelineId));
        Assert.Equal("Quality gate failed: 2 new, 0 fixed", status.Description);

        var note = Assert.Single(server.GitLab.Comments);
        Assert.StartsWith(MergeRequestReporter.SummaryMarker + "\n### Lydius summary", note.Body, StringComparison.Ordinal);
        Assert.Contains("for merge request 12 into develop", output, StringComparison.Ordinal);
        Assert.Contains("GitLab: commit status \"Lydius\" (failed) on feedfac.", output, StringComparison.Ordinal);
        Assert.Contains("GitLab: commented on merge request !12.", output, StringComparison.Ordinal);
        Assert.Contains("Compared with develop", output, StringComparison.Ordinal);
        Assert.Empty(server.GitLab.CreatedThreads); // lockfile findings have no line
    }

    [Fact]
    public async Task Discussions_of_fixed_issues_get_a_reply_and_are_resolved()
    {
        server.BaselineFingerprints = [];
        var gone = new string('a', 64);
        server.GitLab.Threads.Add(new HostThread("d-gone", Mine: true, $"{MergeRequestReporter.FindingMarker}{gone} -->\nold issue", Resolved: false));

        var (_, output, _) = await RunAsync(MergeRequestVariables());

        Assert.Equal(
            ["POST 12 thread d-gone reply", "PUT 12 thread d-gone resolved=True"],
            server.GitLab.Calls.Where(c => c.Contains("d-gone", StringComparison.Ordinal)));
        var (thread, reply) = Assert.Single(server.GitLab.Replies);
        Assert.Equal("d-gone", thread);
        Assert.StartsWith("✅ **Fixed** in `feedfac`: Lydius no longer finds this issue.", reply, StringComparison.Ordinal);
        Assert.True(server.GitLab.Threads.Single().Resolved);
        Assert.Contains("1 resolved (1 fixed, 0 no longer new)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Branch_pipelines_get_a_commit_status_only()
    {
        var variables = MergeRequestVariables();
        foreach (var name in variables.Keys.Where(k => k.StartsWith("CI_MERGE_REQUEST_", StringComparison.Ordinal)).ToList())
        {
            variables.Remove(name);
        }

        var (exitCode, _, _) = await RunAsync(variables); // first analysis: passes

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Null(server.Uploads.Single().MergeRequest);
        Assert.Equal(("success", "Baseline established"), (server.GitLab.Statuses.Single().Status.State, server.GitLab.Statuses[0].Status.Description));
        Assert.Equal(["POST status 0123456789abcdef0123456789abcdef01234567"], server.GitLab.Calls);
    }

    [Fact]
    public async Task Without_a_token_it_explains_how_to_enable_reporting()
    {
        var variables = MergeRequestVariables();
        variables.Remove("LYDIUS_GITLAB_TOKEN");

        var (_, output, _) = await RunAsync(variables);

        Assert.Empty(server.GitLab.Connections);
        Assert.Single(server.Uploads); // the merge request is still sent: it needs no token
        Assert.Contains("GitLab CI: set $LYDIUS_GITLAB_TOKEN", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_gitlab_turns_reporting_off()
    {
        await RunAsync(MergeRequestVariables(), "--no-gitlab");

        Assert.Empty(server.GitLab.Connections);
    }

    [Fact]
    public async Task Gitlab_errors_are_warnings_and_the_exit_code_is_the_gate()
    {
        server.BaselineFingerprints = [];
        server.GitLab.FailWith = 403;

        var (exitCode, _, error) = await RunAsync(MergeRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("warning: GitLab: could not set the commit status. GitLab answered 403.", error, StringComparison.Ordinal);
        Assert.Contains("warning: GitLab: could not comment on merge request !12. GitLab answered 403.", error, StringComparison.Ordinal);
        Assert.Contains("warning: GitLab: GitLab permission hint.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Context_needs_gitlab_ci_and_reads_the_merge_request()
    {
        var variables = MergeRequestVariables();
        variables.Remove("LYDIUS_GITLAB_TOKEN");
        variables["GITLAB_TOKEN"] = "gitlab-fallback-token";

        var context = GitLabContext.Detect(server.Environment(variables));
        variables["GITLAB_CI"] = "false";

        Assert.Equal(new GitLabContext("42", new Uri("https://gitlab.example/api/v4"), "gitlab-fallback-token", 12, 555, TestPaths.Fixture()), context);
        Assert.Null(GitLabContext.Detect(server.Environment(variables)));
    }

    [Fact]
    public async Task Merge_request_title_and_url_come_from_gitlab_variables()
    {
        var variables = MergeRequestVariables();
        variables["CI_MERGE_REQUEST_TITLE"] = "Harden auth flow";
        variables["CI_PROJECT_URL"] = "https://gitlab.example/group/app";

        await RunAsync(variables);
        Assert.Equal(
            new MergeRequestRef("12", "develop", "Harden auth flow", "https://gitlab.example/group/app/-/merge_requests/12"),
            server.Uploads.Single().MergeRequest);

        server.Uploads.Clear();
        variables["CI_MERGE_REQUEST_PROJECT_URL"] = "https://gitlab.example/fork/app/";
        await RunAsync(variables);
        Assert.Equal(
            new MergeRequestRef("12", "develop", "Harden auth flow", "https://gitlab.example/fork/app/-/merge_requests/12"),
            server.Uploads.Single().MergeRequest);
    }

    private static Dictionary<string, string> MergeRequestVariables() => new()
    {
        ["GITLAB_CI"] = "true",
        ["CI_API_V4_URL"] = "https://gitlab.example/api/v4",
        ["CI_PROJECT_ID"] = "42",
        ["CI_PROJECT_DIR"] = TestPaths.Fixture(),
        ["CI_PIPELINE_ID"] = "555",
        ["CI_COMMIT_REF_NAME"] = "main",
        ["CI_COMMIT_SHA"] = "0123456789abcdef0123456789abcdef01234567",
        ["CI_MERGE_REQUEST_IID"] = "12",
        ["CI_MERGE_REQUEST_SOURCE_BRANCH_NAME"] = "feature/x",
        ["CI_MERGE_REQUEST_SOURCE_BRANCH_SHA"] = HeadSha,
        ["CI_MERGE_REQUEST_TARGET_BRANCH_NAME"] = "develop",
        ["LYDIUS_GITLAB_TOKEN"] = "gitlab-test-token",
    };

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(Dictionary<string, string> variables, params string[] extra)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = await LydiusCommandLine.InvokeAsync(
            ["scan", "--path", NuGetApp, "--server", "https://lydius.test", "--token", "lyd_test", .. extra],
            new InvocationConfiguration { Output = output, Error = error },
            server.Environment(variables),
            TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
