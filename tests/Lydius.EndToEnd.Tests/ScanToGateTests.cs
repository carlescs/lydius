extern alias cli;

using System.CommandLine;
using System.Net.Http.Json;
using cli::Lydius.Cli;
using cli::Lydius.Cli.GitHub;
using cli::Lydius.Cli.Reporting;
using cli::Lydius.Cli.Server;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.EndToEnd.Tests;

/// <summary>`lydius scan` → API → PostgreSQL → gate → exit code, across commits and branches; then `lydius issues`.</summary>
public sealed class ScanToGateTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>, IDisposable
{
    private readonly string workspace = Directory.CreateTempSubdirectory("lydius-e2e-").FullName;

    [Fact]
    public async Task Baseline_then_new_issue_then_pull_request_that_fixes_it()
    {
        var (projectId, token) = await server.CreateProjectAsync();

        // 1. First scan of main: lodash 4.17.20 (GHSA-35jh-r3h4-6jhm, high) becomes the baseline.
        CopyFixture("npm-app", "web");
        var first = await ScanAsync(token, "main", "1111111");
        Assert.Equal(ExitCodes.Success, first.ExitCode);
        Assert.Contains("No baseline yet", first.Output, StringComparison.Ordinal);

        // 2. A commit adds a .NET project with vulnerable packages: two new issues fail the gate.
        CopyFixture("nuget-app", "api");
        var second = await ScanAsync(token, "main", "2222222");
        Assert.Equal(ExitCodes.GateFailed, second.ExitCode);
        Assert.Contains("NEW  CRITICAL  GHSA-ghhp-997w-qr28  api/packages.lock.json", second.Output, StringComparison.Ordinal);
        Assert.Contains("NEW  HIGH      GHSA-5crp-9r3c-p9vr  api/packages.lock.json", second.Output, StringComparison.Ordinal);
        Assert.Contains("Compared with main @ 1111111: 2 new, 1 existing, 0 fixed.", second.Output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: FAILED - 2 new critical or high issue(s).", second.Output, StringComparison.Ordinal);

        // 3. A pull request removes the .NET project: compared with main, two issues are fixed, none new.
        Directory.Delete(Path.Combine(workspace, "api"), recursive: true);
        var pullRequest = await ScanAsync(token, "fix/remove-api", "3333333");
        Assert.Equal(ExitCodes.Success, pullRequest.ExitCode);
        Assert.Contains("Compared with main @ 2222222: 0 new, 1 existing, 2 fixed.", pullRequest.Output, StringComparison.Ordinal);

        await using var db = server.Database.CreateDbContext();
        var mainIssues = await db.Issues
            .Where(i => i.ProjectId == projectId && db.Branches.Any(b => b.Id == i.BranchId && b.IsMain))
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(3, mainIssues.Count);
        Assert.All(mainIssues, i => Assert.Equal(IssueStatus.Open, i.Status)); // main itself has not changed
        Assert.Equal(3, await db.Analyses.CountAsync(a => a.Branch!.ProjectId == projectId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Every_scan_of_a_merge_request_answers_for_what_it_introduces()
    {
        var (_, token) = await server.CreateProjectAsync();
        CopyFixture("npm-app", "web");
        Assert.Equal(ExitCodes.Success, (await ScanAsync(token, "main", "1111111")).ExitCode);

        // A merge request adds vulnerable .NET packages. Pushing again without fixing them still fails:
        // each scan is compared with the target branch, not with the request's previous scan.
        CopyFixture("nuget-app", "api");
        string[] mergeRequest = ["--merge-request", "8", "--target-branch", "main"];
        var first = await ScanAsync(token, "feature/api", "2222222", extra: mergeRequest);
        var second = await ScanAsync(token, "feature/api", "3333333", extra: mergeRequest);

        foreach (var scan in new[] { first, second })
        {
            Assert.Equal(ExitCodes.GateFailed, scan.ExitCode);
            Assert.Contains("for merge request 8 into main", scan.Output, StringComparison.Ordinal);
            Assert.Contains("Compared with main @ 1111111: 2 new, 1 existing, 0 fixed.", scan.Output, StringComparison.Ordinal);
        }

        // Without the merge request, the branch's second scan is compared with its first and passes.
        var branchScan = await ScanAsync(token, "feature/api", "4444444");
        Assert.Equal(ExitCodes.Success, branchScan.ExitCode);
        Assert.Contains("Compared with feature/api @ 3333333: 0 new", branchScan.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_wrong_token_is_an_error_not_a_gate_failure()
    {
        CopyFixture("npm-app", "web");

        var result = await ScanAsync("lyd_wrong", "main", "1111111");

        Assert.Equal(ExitCodes.Error, result.ExitCode);
        Assert.Contains("rejected the project token", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pull_request_scans_report_the_servers_summary_to_github()
    {
        var (_, token) = await server.CreateProjectAsync();
        CopyFixture("npm-app", "web");
        await ScanAsync(token, "main", "1111111");
        CopyFixture("nuget-app", "api");
        var eventFile = Path.Combine(Path.GetTempPath(), $"lydius-event-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(eventFile, """{"pull_request":{"number":12,"head":{"sha":"2222222222"}}}""", TestContext.Current.CancellationToken);
        var github = new RecordingGitHub();

        var result = await ScanAsync(token, "feature/api", commit: null, github, new()
        {
            ["GITHUB_ACTIONS"] = "true",
            ["GITHUB_REPOSITORY"] = "acme/shop",
            ["GITHUB_TOKEN"] = "ghs_test",
            ["GITHUB_EVENT_PATH"] = eventFile,
            ["GITHUB_WORKSPACE"] = workspace,
            ["GITHUB_SHA"] = "9999999999",
        });
        File.Delete(eventFile);

        Assert.Equal(ExitCodes.GateFailed, result.ExitCode);
        var run = Assert.Single(github.CheckRuns);
        Assert.Equal(("acme/shop", "2222222222", "failure"), (github.Context!.Repository, run.HeadSha, run.Conclusion));
        Assert.Equal(["api/packages.lock.json", "api/packages.lock.json"], run.Output.Annotations.Select(a => a.Path));
        Assert.StartsWith("http://localhost/analyses/", run.DetailsUrl!.AbsoluteUri, StringComparison.Ordinal);

        var (number, body) = Assert.Single(github.Comments);
        Assert.Equal("12", number);
        Assert.StartsWith(MergeRequestReporter.SummaryMarker + "\n### ❌ Lydius quality gate: failed", body, StringComparison.Ordinal);
        Assert.Contains("Compared with `main` @ `1111111`: **2 new**, 1 existing, 0 fixed.", body, StringComparison.Ordinal);
        Assert.Contains("| 🔴 Critical | `GHSA-ghhp-997w-qr28` | `api/packages.lock.json` |", body, StringComparison.Ordinal);
        Assert.Contains("[Open the analysis in Lydius](" + run.DetailsUrl.AbsoluteUri + ")", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Issues_lists_what_the_last_scan_found_and_shows_each_one()
    {
        var (_, token) = await server.CreateProjectAsync();
        CopyFixture("npm-app", "web");
        await ScanAsync(token, "main", "1111111");
        CopyFixture("nuget-app", "api");
        await ScanAsync(token, "main", "2222222");

        var list = await RunAsync(token, "issues", "--severity", "Critical");
        var all = await RunAsync(token, "issues", "--json");
        var id = System.Text.Json.JsonElement.Parse(all.Output).GetProperty("items")[0].GetProperty("id").GetInt64();
        var show = await RunAsync(token, "issues", "show", id.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal((ExitCodes.Success, ExitCodes.Success, ExitCodes.Success), (list.ExitCode, all.ExitCode, show.ExitCode));
        Assert.Contains("1 open issue(s) on main @ 2222222", list.Output, StringComparison.Ordinal);
        Assert.Contains("Critical  GHSA-ghhp-997w-qr28  api/packages.lock.json  (new)", list.Output, StringComparison.Ordinal);
        Assert.Contains("\"total\": 3", all.Output, StringComparison.Ordinal);
        Assert.Contains($"Issue {id}: Critical Sca · GHSA-ghhp-997w-qr28 (new)", show.Output, StringComparison.Ordinal);
        Assert.Contains("How the package gets in:", show.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_fixing_scan_uploads_the_code_that_fixed_the_issue()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        var ct = TestContext.Current.CancellationToken;
        var file = Path.Combine(workspace, "Hashing.cs");
        var padding = string.Concat(Enumerable.Range(1, 6).Select(i => $"    int F{i}() => {i};\n"));
        await File.WriteAllTextAsync(
            file, "class Hashing\n{\n" + padding + "    byte[] Hash(byte[] b) => System.Security.Cryptography.MD5.HashData(b);\n}\n", ct);
        Assert.Equal(ExitCodes.Success, (await ScanAsync(token, "main", "1111111")).ExitCode);

        // The fix adds a line above the method and replaces MD5 with SHA-256.
        await File.WriteAllTextAsync(
            file,
            "using System.Security.Cryptography;\n\nclass Hashing\n{\n" + padding + "    byte[] Hash(byte[] b) => SHA256.HashData(b);\n}\n",
            ct);
        var fixing = await ScanAsync(token, "main", "2222222");

        Assert.Equal(ExitCodes.Success, fixing.ExitCode);
        Assert.Contains("Uploaded the code that fixed 1 issue(s).", fixing.Output, StringComparison.Ordinal);
        await using var db = server.Database.CreateDbContext();
        var analysisId = await db.Analyses
            .Where(a => a.CommitSha == "2222222" && a.Branch!.ProjectId == projectId)
            .Select(a => a.Id)
            .SingleAsync(ct);
        var fix = await db.FixSnippets.Include(f => f.SnippetBlob).SingleAsync(f => f.AnalysisId == analysisId, ct);
        Assert.False(fix.FileRemoved);
        Assert.Contains("SHA256.HashData(b);", fix.SnippetBlob!.Content, StringComparison.Ordinal);
        Assert.DoesNotContain("MD5", fix.SnippetBlob.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Coverage_of_new_code_fails_a_merge_request_that_leaves_changed_lines_untested()
    {
        var ct = TestContext.Current.CancellationToken;
        var (projectId, token) = await server.CreateProjectAsync();
        using (var admin = server.CreateClient(LydiusTestServer.AdminKey))
        {
            var gate = new Lydius.Core.Contracts.QualityGatePolicy(
                [], [new(Lydius.Core.Contracts.CoverageScope.New, Lydius.Core.Contracts.CoverageMetric.Lines, 80)]);
            var response = await admin.PatchAsJsonAsync($"/api/admin/projects/{projectId}", new { qualityGate = gate }, ct);
            response.EnsureSuccessStatusCode();
        }

        // main: the coverage fixture, its reports written elsewhere (as CI would) and named with --coverage.
        foreach (var file in Directory.EnumerateFiles(TestPaths.Fixture("coverage", "repo"), "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(workspace, Path.GetRelativePath(TestPaths.Fixture("coverage", "repo"), file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }

        await GitAsync("init", "--quiet", "--initial-branch", "main");
        var main = await CommitAsync("init");
        string[] reports = ["--coverage", TestPaths.Fixture("coverage", "reports", "lcov.info"), TestPaths.Fixture("coverage", "reports", "coverage.cobertura.xml")];
        var first = await ScanAsync(token, "main", main, extra: reports);
        Assert.Equal(ExitCodes.Success, first.ExitCode);
        Assert.Contains("Coverage: 70% of 10 line(s).", first.Output, StringComparison.Ordinal);

        // A merge request changes math.ts lines 6 (covered) and 8 (not covered): 50% of new code is covered.
        var math = Path.Combine(workspace, "web", "math.ts");
        var lines = await File.ReadAllLinesAsync(math, ct);
        lines[5] += " // capped";
        lines[7] += " // as is";
        await File.WriteAllLinesAsync(math, lines, ct);
        var feature = await CommitAsync("change math");
        var mergeRequest = await ScanAsync(token, "feature/math", feature, extra: [.. reports, "--merge-request", "3", "--target-branch", "main"]);

        Assert.Equal(ExitCodes.GateFailed, mergeRequest.ExitCode);
        Assert.Contains($"Coverage on new code: lines changed since {main[..7]} (main) in 1 file(s).", mergeRequest.Output, StringComparison.Ordinal);
        Assert.Contains("Quality gate: FAILED - new-code line coverage 50% (min 80%).", mergeRequest.Output, StringComparison.Ordinal);

        await using var db = server.Database.CreateDbContext();
        var analysis = await db.Analyses.SingleAsync(a => a.Branch!.ProjectId == projectId && a.MergeRequestId == "3", ct);
        Assert.Equal((2, 1), (analysis.NewCoverableLines, analysis.NewCoveredLines));
        Assert.NotNull(analysis.CoverageHash);
    }

    private async Task<string> CommitAsync(string message)
    {
        await GitAsync("add", ".");
        await GitAsync("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", message);
        return await GitAsync("rev-parse", "HEAD");
    }

    private async Task<string> GitAsync(params string[] arguments)
    {
        var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = workspace, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = System.Diagnostics.Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0 ? output.Trim() : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {error}");
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string token, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var environment = new CliEnvironment(
            _ => null,
            (_, t) => new LydiusApiClient(server.CreateClient(t)),
            _ => throw new InvalidOperationException("No GitHub calls expected."),
            _ => throw new InvalidOperationException("No GitLab calls expected."),
            _ => throw new InvalidOperationException("No Azure DevOps calls expected."));

        var exitCode = await LydiusCommandLine.InvokeAsync(
            [.. args, "--server", "http://localhost", "--token", token],
            new InvocationConfiguration { Output = output, Error = error },
            environment,
            TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }

    private async Task<(int ExitCode, string Output, string Error)> ScanAsync(
        string token, string branch, string? commit, RecordingGitHub? github = null, Dictionary<string, string>? variables = null, string[]? extra = null)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var environment = new CliEnvironment(
            name => variables?.GetValueOrDefault(name),
            (_, t) => new LydiusApiClient(server.CreateClient(t)),
            context => github is null
                ? throw new InvalidOperationException("Not in GitHub Actions: no GitHub calls expected.")
                : github.ConnectTo(context),
            _ => throw new InvalidOperationException("Not in GitLab CI: no GitLab calls expected."),
            _ => throw new InvalidOperationException("Not in Azure Pipelines: no Azure DevOps calls expected."));

        string[] revision = commit is null ? ["--branch", branch] : ["--branch", branch, "--commit", commit];
        var exitCode = await LydiusCommandLine.InvokeAsync(
            ["scan", "--path", workspace, "--server", "http://localhost", "--token", token, .. revision, .. extra ?? []],
            new InvocationConfiguration { Output = output, Error = error },
            environment,
            TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }

    private void CopyFixture(string fixture, string target)
    {
        var source = TestPaths.Fixture("sca", fixture);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(workspace, target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
    }

    public void Dispose() => Directory.Delete(workspace, recursive: true);

    /// <summary>Records check runs and summary comments; the pull request has no diff and no comments yet.</summary>
    private sealed class RecordingGitHub : IGitHubClient
    {
        public GitHubContext? Context { get; private set; }

        public List<CheckRun> CheckRuns { get; } = [];

        public List<(string Number, string Body)> Comments { get; } = [];

        public string Name => "GitHub";

        public string? PermissionHint => null;

        public RecordingGitHub ConnectTo(GitHubContext context)
        {
            Context = context;
            return this;
        }

        public string Describe(string mergeRequest) => $"pull request #{mergeRequest}";

        public Task<long> CreateCheckRunAsync(CheckRun run, CancellationToken ct)
        {
            CheckRuns.Add(run);
            return Task.FromResult(1L);
        }

        public Task UpdateCheckRunAsync(long checkRunId, CheckRunOutput output, CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<HostComment>> ListCommentsAsync(string mergeRequest, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HostComment>>([]);

        public Task CreateCommentAsync(string mergeRequest, string body, CancellationToken ct)
        {
            Comments.Add((mergeRequest, body));
            return Task.CompletedTask;
        }

        public Task UpdateCommentAsync(string mergeRequest, HostComment comment, string body, CancellationToken ct) => Task.CompletedTask;

        public Task<ChangedLines?> GetChangedLinesAsync(string mergeRequest, string commit, CancellationToken ct) =>
            Task.FromResult<ChangedLines?>(new ChangedLines(commit, new Dictionary<string, ChangedFile>()));

        public Task<IReadOnlyList<HostThread>> ListLineThreadsAsync(string mergeRequest, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HostThread>>([]);

        public Task CreateLineThreadAsync(string mergeRequest, ChangedLines changes, string path, int line, string body, CancellationToken ct) =>
            throw new InvalidOperationException("Lockfile findings have no line.");

        public Task SetThreadResolvedAsync(string mergeRequest, HostThread thread, bool resolved, CancellationToken ct) => Task.CompletedTask;

        public Task ReplyToThreadAsync(string mergeRequest, HostThread thread, string body, CancellationToken ct) => Task.CompletedTask;
    }
}
