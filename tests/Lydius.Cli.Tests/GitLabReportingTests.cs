using System.CommandLine;
using Lydius.Cli.GitLab;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> in GitLab CI: the commit status, the merge request note and discussions on changed lines.</summary>
public sealed class GitLabReportingTests
{
    private const string HeadSha = "feedface0000000000000000000000000000beef";
    private static readonly string NuGetApp = TestPaths.Fixture("sca", "nuget-app");
    private static readonly Uri AnalysisUrl = new("http://lydius.test/analyses/1");

    private readonly FakeLydiusServer server = new();

    [Fact]
    public async Task Merge_request_pipelines_send_the_request_set_a_status_and_comment()
    {
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(MergeRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        var upload = Assert.Single(server.Uploads);
        Assert.Equal(("feature/x", HeadSha, new MergeRequestRef("12", "develop")), (upload.Branch, upload.CommitSha, upload.MergeRequest));
        Assert.Equal((new Uri("https://gitlab.example/api/v4"), "gitlab-test-token"), Assert.Single(server.GitLab.Connections));

        var (sha, status) = Assert.Single(server.GitLab.Statuses);
        Assert.Equal((HeadSha, "failed", "Lydius", AnalysisUrl, 555L), (sha, status.State, status.Name, status.TargetUrl, status.PipelineId));
        Assert.Equal("Quality gate failed: 2 new, 0 fixed", status.Description);

        var note = Assert.Single(server.GitLab.Notes);
        Assert.StartsWith(GitLabReporter.NoteMarker + "\n### Lydius summary", note.Body, StringComparison.Ordinal);
        Assert.Contains("for merge request 12 into develop", output, StringComparison.Ordinal);
        Assert.Contains("GitLab: commit status \"Lydius\" (failed) on feedfac.", output, StringComparison.Ordinal);
        Assert.Contains("GitLab: commented on merge request !12.", output, StringComparison.Ordinal);
        Assert.Contains("Compared with develop", output, StringComparison.Ordinal);

        // Lockfile findings have no line, so no discussions; the summary note lists them.
        Assert.Empty(server.GitLab.CreatedDiscussions);
    }

    [Fact]
    public async Task Later_scans_update_the_tokens_note_and_leave_others_alone()
    {
        server.BaselineFingerprints = [];
        server.GitLab.Notes.Add(new Note(1, GitLabReporter.NoteMarker + "\nquoted by a person", false, new GitLabUser(5, "someone")));
        server.GitLab.Notes.Add(new Note(2, GitLabReporter.NoteMarker + "\nold summary", false, FakeGitLab.Me));

        var (_, output, _) = await RunAsync(MergeRequestVariables());

        Assert.Equal(2, server.GitLab.Notes.Count);
        Assert.EndsWith("quoted by a person", server.GitLab.Notes[0].Body, StringComparison.Ordinal);
        Assert.Contains("2 new issue(s).", server.GitLab.Notes[1].Body, StringComparison.Ordinal);
        Assert.Contains("GitLab: updated the summary comment on merge request !12.", output, StringComparison.Ordinal);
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
        Assert.Equal("main", server.Uploads.Single().Branch);
        Assert.Equal(("success", "Baseline established"), (server.GitLab.Statuses.Single().Status.State, server.GitLab.Statuses[0].Status.Description));
        Assert.Equal(["POST 42 status 0123456789abcdef0123456789abcdef01234567"], server.GitLab.Calls);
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
        Assert.Contains("warning: GitLab: could not read the token's user, so merge request !12 gets no comments.", error, StringComparison.Ordinal);
        Assert.Contains("needs the `api` scope", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task New_issues_on_added_lines_get_a_discussion_each()
    {
        var gitlab = new FakeGitLab();
        gitlab.Diffs.Add(new MergeRequestDiff("src/Old.cs", "src/Db.cs", "@@ -1,3 +1,4 @@\n using System;\n-var a = 1;\n+var a = Query(input);\n+var b = 2;\n end\n", DeletedFile: false));
        gitlab.Diffs.Add(new MergeRequestDiff("src/Gone.cs", "src/Gone.cs", "@@ -1 +0,0 @@\n-x\n", DeletedFile: true));
        var onAdded = Sast("csharp/sql-injection", Severity.High, "src/Db.cs", 2, "SQL built from `input` @here");
        var onContext = Sast("csharp/weak-hash", Severity.Medium, "src/Db.cs", 1);
        var notNew = Sast("csharp/weak-hash", Severity.Medium, "src/Db.cs", 3);
        var findings = new[] { onAdded, onContext, notNew };

        var output = await ReportAsync(gitlab, findings, Response(onAdded, onContext));

        var (body, position) = Assert.Single(gitlab.CreatedDiscussions);
        Assert.Equal(new DiffPosition("base0000000", "start000000", HeadSha, "src/Old.cs", "src/Db.cs", 2), position);
        Assert.Equal(
            GitLabReporter.FindingMarker + onAdded.Fingerprint.Value + " -->\n"
            + "🟠 **High** · `csharp/sql-injection`\n\n"
            + "SQL built from \\`input\\` @​here\n\n"
            + "[Rule details](https://lydius.test/rules/csharp/sql-injection) · [Open the analysis in Lydius](http://lydius.test/analyses/1)\n",
            body);
        Assert.Contains("GitLab: 1 new comment(s) on the changed lines of merge request !12.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Later_scans_keep_their_discussions_reopen_returning_issues_and_resolve_gone_ones()
    {
        var gitlab = new FakeGitLab();
        gitlab.Diffs.Add(new MergeRequestDiff("a.cs", "a.cs", "@@ -0,0 +1,3 @@\n+one\n+two\n+three\n", DeletedFile: false));
        var kept = Sast("r/kept", Severity.High, "a.cs", 1);
        var returning = Sast("r/returning", Severity.High, "a.cs", 2);
        var gone = Sast("r/gone", Severity.High, "a.cs", 3);
        gitlab.Discussions.Add(Ours("d-kept", kept, resolved: false));
        gitlab.Discussions.Add(Ours("d-returning", returning, resolved: true));
        gitlab.Discussions.Add(Ours("d-gone", gone, resolved: false));
        gitlab.Discussions.Add(new Discussion("d-person", [new Note(9, GitLabReporter.FindingMarker + gone.Fingerprint.Value + " -->", false, new GitLabUser(5, "someone"), true)]));

        var output = await ReportAsync(gitlab, [kept, returning], Response(kept, returning));

        Assert.Empty(gitlab.CreatedDiscussions);
        Assert.Equal(
            ["PUT 42 !12 discussion d-returning resolved=False", "PUT 42 !12 discussion d-gone resolved=True"],
            gitlab.Calls.Where(c => c.Contains("resolved", StringComparison.Ordinal)));
        Assert.Contains("0 new comment(s) on the changed lines of merge request !12, 1 reopened, 1 resolved (no longer new).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task At_most_fifty_discussions_per_scan_most_severe_first()
    {
        var gitlab = new FakeGitLab();
        gitlab.Diffs.Add(new MergeRequestDiff("a.cs", "a.cs", "@@ -0,0 +1,60 @@\n" + string.Concat(Enumerable.Range(1, 60).Select(i => $"+line {i}\n")), DeletedFile: false));
        var findings = Enumerable.Range(1, 60).Select(i => Sast($"r/{i}", i == 60 ? Severity.Critical : Severity.Low, "a.cs", i)).ToArray();

        var output = await ReportAsync(gitlab, findings, Response(findings));

        Assert.Equal(GitLabReporter.MaxNewDiscussions, gitlab.CreatedDiscussions.Count);
        Assert.Equal(60, gitlab.CreatedDiscussions[0].Position.NewLine);
        Assert.Contains("; 10 more only in the summary.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_discussions_when_the_merge_request_moved_on()
    {
        var gitlab = new FakeGitLab { DiffRefs = new DiffRefs("b", "s", "0000000000000000000000000000000000000001") };
        var finding = Sast("r/x", Severity.High, "a.cs", 1);

        var output = await ReportAsync(gitlab, [finding], Response(finding));

        Assert.Empty(gitlab.CreatedDiscussions);
        Assert.DoesNotContain(gitlab.Calls, c => c.EndsWith("diffs", StringComparison.Ordinal));
        Assert.Contains("merge request !12 is now at 0000000, not feedfac", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Diff_paths_are_relative_to_the_project_directory()
    {
        var gitlab = new FakeGitLab();
        gitlab.Diffs.Add(new MergeRequestDiff("services/api/a.cs", "services/api/a.cs", "@@ -0,0 +1 @@\n+x\n", DeletedFile: false));
        var finding = Sast("r/x", Severity.High, "a.cs", 1);
        var context = Context() with { ProjectDir = "/builds/group/repo" };

        await GitLabReporter.ReportAsync(
            context, gitlab, "/builds/group/repo/services/api", HeadSha, [finding], Response(finding), TextWriter.Null, TextWriter.Null, TestContext.Current.CancellationToken);

        Assert.Equal("services/api/a.cs", Assert.Single(gitlab.CreatedDiscussions).Position.NewPath);
    }

    [Theory]
    [InlineData(GitLabReporter.FindingMarker + "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef -->\nbody", true)]
    [InlineData(GitLabReporter.FindingMarker + "nothex -->", false)]
    [InlineData("<!-- lydius:summary -->", false)]
    [InlineData(null, false)]
    public void Only_the_clis_own_markers_carry_a_fingerprint(string? body, bool expected) =>
        Assert.Equal(expected, GitLabReporter.FingerprintOf(body) is not null);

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
            ["scan", "--path", NuGetApp, "--server", "http://lydius.test", "--token", "lyd_test", .. extra],
            new InvocationConfiguration { Output = output, Error = error },
            server.Environment(variables),
            TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }

    private static GitLabContext Context() => new("42", new Uri("https://gitlab.example/api/v4"), "t", 12, 555, ProjectDir: null);

    private static async Task<string> ReportAsync(FakeGitLab gitlab, IReadOnlyList<Finding> findings, AnalysisUploadResponse result)
    {
        using var output = new StringWriter();
        await GitLabReporter.ReportAsync(Context(), gitlab, "/src", HeadSha, findings, result, output, TextWriter.Null, TestContext.Current.CancellationToken);
        return output.ToString();
    }

    private static Finding Sast(string ruleId, Severity severity, string path, int line, string message = "m") => new()
    {
        RuleId = ruleId,
        Kind = FindingKind.Sast,
        Severity = severity,
        Message = message,
        Location = new SourceLocation(path, line),
        Fingerprint = Fingerprint.Compute(ruleId, path, null, $"{line}"),
        HelpUri = new Uri($"https://lydius.test/rules/{ruleId}"),
    };

    private static Discussion Ours(string id, Finding finding, bool resolved) =>
        new(id, [new Note(id.GetHashCode(StringComparison.Ordinal), GitLabReporter.DiscussionBody(finding, null), false, FakeGitLab.Me, true, resolved)]);

    private static AnalysisUploadResponse Response(params Finding[] newFindings) => new(
        Guid.NewGuid(), "p", "feature/x", Guid.NewGuid(), "develop", "abc", GateStatus.Failed, "r", newFindings.Length, 0, 0,
        [.. newFindings.Select(f => f.Fingerprint.Value)], AnalysisUrl, "summary");
}
