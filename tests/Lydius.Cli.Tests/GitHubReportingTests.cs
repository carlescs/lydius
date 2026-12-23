using System.CommandLine;
using System.Text.Json;
using Lydius.Cli.GitHub;
using Lydius.Cli.Reporting;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> in GitHub Actions: check runs, annotations and the pull request comment.</summary>
public sealed class GitHubReportingTests : IDisposable
{
    private const string HeadSha = "feedface0000000000000000000000000000beef";
    private static readonly string NuGetApp = TestPaths.Fixture("sca", "nuget-app");

    private readonly FakeLydiusServer server = new();
    private readonly DirectoryInfo eventDirectory = Directory.CreateTempSubdirectory("lydius-github-");
    private readonly string eventFile;

    public GitHubReportingTests() => eventFile = Path.Combine(eventDirectory.FullName, "event.json");

    [Fact]
    public async Task Pull_requests_get_a_check_run_on_the_head_commit_and_a_summary_comment()
    {
        server.BaselineFingerprints = [];

        var (exitCode, output, _) = await RunAsync(PullRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Equal(HeadSha, server.Uploads.Single().CommitSha); // not GITHUB_SHA, the merge commit
        var connection = Assert.Single(server.GitHub.Connections);
        Assert.Equal((new Uri("https://api.github.com/"), "ghs_test", "owner/repo"), (connection.ApiUrl, connection.Token, connection.Repository));

        var run = Assert.Single(server.GitHub.CheckRuns);
        Assert.Equal(("Lydius", HeadSha, "completed", "failure"), (run.Name, run.HeadSha, run.Status, run.Conclusion));
        Assert.Equal(new Uri("https://lydius.test/analyses/1"), run.DetailsUrl);
        Assert.Equal("Quality gate failed: 2 new, 0 fixed", run.Output.Title);
        Assert.Contains("2 new issue(s).", run.Output.Summary, StringComparison.Ordinal);
        Assert.Equal(
            [
                new CheckRunAnnotation("sca/nuget-app/packages.lock.json", 1, 1, "failure", "", "GHSA-ghhp-997w-qr28 (Critical)"),
                new CheckRunAnnotation("sca/nuget-app/packages.lock.json", 1, 1, "failure", "", "GHSA-5crp-9r3c-p9vr (High)"),
            ],
            run.Output.Annotations.Select(a => a with { Message = "" }));

        var comment = Assert.Single(server.GitHub.Comments);
        Assert.StartsWith(MergeRequestReporter.SummaryMarker + "\n### Lydius summary", comment.Body, StringComparison.Ordinal);
        Assert.Contains("GitHub: check run \"Lydius\" (failure) on feedfac with 2 annotation(s).", output, StringComparison.Ordinal);
        Assert.Contains("GitHub: commented on pull request #7.", output, StringComparison.Ordinal);
        Assert.Contains("Details: https://lydius.test/analyses/1", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Later_scans_update_the_bots_comment_and_leave_others_alone()
    {
        server.BaselineFingerprints = [];
        server.GitHub.Comments.Add(new HostComment("1", Mine: false, MergeRequestReporter.SummaryMarker + "\nquoted by a person"));
        server.GitHub.Comments.Add(new HostComment("2", Mine: true, MergeRequestReporter.SummaryMarker + "\nold summary"));

        var (_, output, _) = await RunAsync(PullRequestVariables());

        Assert.Equal(2, server.GitHub.Comments.Count);
        Assert.EndsWith("quoted by a person", server.GitHub.Comments[0].Body, StringComparison.Ordinal);
        Assert.Contains("2 new issue(s).", server.GitHub.Comments[1].Body, StringComparison.Ordinal);
        Assert.Contains("GitHub: updated the summary comment on pull request #7.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clean_pull_requests_get_a_summary_comment_too()
    {
        var (exitCode, output, _) = await RunAsync(PullRequestVariables()); // first analysis: nothing is new

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal("success", Assert.Single(server.GitHub.CheckRuns).Conclusion);
        Assert.Equal("Baseline established", server.GitHub.CheckRuns[0].Output.Title);
        Assert.Empty(server.GitHub.CheckRuns[0].Output.Annotations);
        Assert.StartsWith(MergeRequestReporter.SummaryMarker, Assert.Single(server.GitHub.Comments).Body, StringComparison.Ordinal);
        Assert.Contains("GitHub: commented on pull request #7.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pushes_get_a_check_run_on_the_pushed_commit_only()
    {
        server.BaselineFingerprints = [];
        await File.WriteAllTextAsync(eventFile, """{"ref":"refs/heads/main","after":"abc"}""", TestContext.Current.CancellationToken);
        var variables = PullRequestVariables();
        variables["GITHUB_REF_NAME"] = "main";
        variables.Remove("GITHUB_HEAD_REF");

        await RunAsync(variables);

        Assert.Equal("0123456789abcdef0123456789abcdef01234567", Assert.Single(server.GitHub.CheckRuns).HeadSha);
        Assert.Equal(["POST check-run"], server.GitHub.Calls);
    }

    [Fact]
    public async Task Pull_requests_get_review_comments_on_new_issues_in_added_lines()
    {
        var finding = new Finding
        {
            RuleId = "csharp/weak-hash",
            Kind = FindingKind.Sast,
            Severity = Severity.Medium,
            Message = "MD5",
            Location = new SourceLocation("src/A.cs", 4),
            Fingerprint = Fingerprint.Compute("csharp/weak-hash", "src/A.cs", null, "md5"),
        };
        var github = new FakeGitHub();
        github.AddFile("services/api/src/A.cs", 3, 4);
        var context = new GitHubContext("owner/repo", GitHubContext.DefaultApiUrl, "t", 7, FakeMergeRequestHost.HeadSha, "/w/repo");
        using var output = new StringWriter();

        var report = new CiReport("/w/repo/services/api", "0000000000", [finding], Response([finding.Fingerprint.Value]), output, TextWriter.Null);
        await GitHubReporter.ReportAsync(context, github, report, TestContext.Current.CancellationToken);

        Assert.Equal(("services/api/src/A.cs", 4), (github.CreatedThreads.Single().Path, github.CreatedThreads[0].Line));
        Assert.Contains("GitHub: 1 new comment(s) on the changed lines of pull request #7.", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_token_it_explains_how_to_enable_reporting()
    {
        var variables = PullRequestVariables();
        variables.Remove("GITHUB_TOKEN");

        var (exitCode, output, _) = await RunAsync(variables);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Empty(server.GitHub.Connections);
        Assert.Contains("set GITHUB_TOKEN on this step", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_github_turns_reporting_off()
    {
        await RunAsync(PullRequestVariables(), "--no-github");

        Assert.Empty(server.GitHub.Connections);
    }

    [Fact]
    public async Task Github_errors_are_warnings_and_the_exit_code_is_the_gate()
    {
        server.BaselineFingerprints = [];
        server.GitHub.FailWith = 403;

        var (exitCode, _, error) = await RunAsync(PullRequestVariables());

        Assert.Equal(ExitCodes.GateFailed, exitCode);
        Assert.Contains("warning: GitHub: could not create the check run. GitHub answered 403.", error, StringComparison.Ordinal);
        Assert.Contains("warning: GitHub: could not comment on pull request #7.", error, StringComparison.Ordinal);
        Assert.Contains("warning: GitHub: GitHub permission hint.", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Annotations_are_sent_fifty_at_a_time_most_severe_first()
    {
        var findings = Enumerable.Range(0, 120)
            .Select(i => new Finding
            {
                RuleId = "csharp/weak-hash",
                Kind = FindingKind.Sast,
                Severity = i == 119 ? Severity.Critical : Severity.Medium,
                Message = "m",
                Location = new SourceLocation($"F{i:000}.cs", i + 1),
                Fingerprint = Fingerprint.Compute("r", $"F{i}.cs", null, null),
            })
            .ToList();
        var result = Response(findings.Select(f => f.Fingerprint.Value).ToList());
        var context = new GitHubContext("owner/repo", GitHubContext.DefaultApiUrl, "t", null, null, Workspace: null);
        var github = new FakeGitHub();

        var report = new CiReport("/src", "abc", findings, result, TextWriter.Null, TextWriter.Null);
        await GitHubReporter.ReportAsync(context, github, report, TestContext.Current.CancellationToken);

        var run = Assert.Single(github.CheckRuns);
        Assert.Equal(50, run.Output.Annotations.Count);
        Assert.Equal(("F119.cs", "failure"), (run.Output.Annotations[0].Path, run.Output.Annotations[0].AnnotationLevel));
        Assert.Equal([50, 20], github.CheckRunUpdates.Select(u => u.Annotations.Count));
        Assert.Equal(["POST check-run", "PATCH check-run 42", "PATCH check-run 42"], github.Calls);
    }

    [Theory]
    [InlineData(null, "/w/repo", "")]
    [InlineData("/w/repo", "/w/repo", "")]
    [InlineData("/w/repo", "/w/repo/services/api", "services/api/")]
    [InlineData("/w/repo", "/elsewhere", null)]
    public void Annotation_paths_are_relative_to_the_repository(string? repositoryRoot, string scanRoot, string? expected) =>
        Assert.Equal(expected, RepositoryPaths.Prefix(repositoryRoot, scanRoot));

    [Fact]
    public void Context_needs_github_actions_and_reads_the_pull_request_from_the_event()
    {
        File.WriteAllText(eventFile, JsonSerializer.Serialize(new { action = "opened", pull_request = new { number = 7, head = new { sha = HeadSha } } }));
        var variables = PullRequestVariables();

        var context = GitHubContext.Detect(Environment(variables));
        variables["GITHUB_ACTIONS"] = "false";

        Assert.Equal(new GitHubContext("owner/repo", GitHubContext.DefaultApiUrl, "ghs_test", 7, HeadSha, TestPaths.Fixture()), context);
        Assert.Null(GitHubContext.Detect(Environment(variables)));
    }

    [Fact]
    public async Task Pull_request_title_and_url_come_from_event_or_server_url_fallback()
    {
        await File.WriteAllTextAsync(
            eventFile,
            JsonSerializer.Serialize(new
            {
                pull_request = new
                {
                    number = 7,
                    title = "Add security checks",
                    html_url = "https://github.com/owner/repo/pull/7",
                    head = new { sha = HeadSha },
                },
            }),
            TestContext.Current.CancellationToken);

        var firstVariables = PullRequestVariables();
        firstVariables["GITHUB_BASE_REF"] = "main";
        await RunAsync(firstVariables);
        Assert.Equal(
            new MergeRequestRef("7", "main", "Add security checks", "https://github.com/owner/repo/pull/7"),
            server.Uploads.Single().MergeRequest);

        server.Uploads.Clear();
        await File.WriteAllTextAsync(
            eventFile,
            JsonSerializer.Serialize(new { pull_request = new { number = 7, title = "Fallback URL PR", head = new { sha = HeadSha } } }),
            TestContext.Current.CancellationToken);
        var variables = PullRequestVariables();
        variables["GITHUB_SERVER_URL"] = "https://github.example.com";
        variables["GITHUB_BASE_REF"] = "develop";

        await RunAsync(variables);
        Assert.Equal(
            new MergeRequestRef("7", "develop", "Fallback URL PR", "https://github.example.com/owner/repo/pull/7"),
            server.Uploads.Single().MergeRequest);
    }

    public void Dispose() => eventDirectory.Delete(recursive: true);

    private Dictionary<string, string> PullRequestVariables()
    {
        if (!File.Exists(eventFile))
        {
            File.WriteAllText(eventFile, JsonSerializer.Serialize(new { pull_request = new { number = 7, head = new { sha = HeadSha } } }));
        }

        return new()
        {
            ["GITHUB_ACTIONS"] = "true",
            ["GITHUB_REPOSITORY"] = "owner/repo",
            ["GITHUB_TOKEN"] = "ghs_test",
            ["GITHUB_EVENT_PATH"] = eventFile,
            ["GITHUB_WORKSPACE"] = TestPaths.Fixture(),
            ["GITHUB_HEAD_REF"] = "feature/x",
            ["GITHUB_SHA"] = "0123456789abcdef0123456789abcdef01234567",
        };
    }

    private CliEnvironment Environment(Dictionary<string, string> variables) => server.Environment(variables);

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

    private static AnalysisUploadResponse Response(List<string> newFingerprints) => new(
        Guid.NewGuid(), "p", "main", Guid.NewGuid(), "main", "abc", GateStatus.Failed, "r", newFingerprints.Count, 0, 0, newFingerprints, null, "summary");
}
