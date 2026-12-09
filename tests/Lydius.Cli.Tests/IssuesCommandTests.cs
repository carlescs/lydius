using System.CommandLine;
using System.Net;
using System.Text.Json;
using Lydius.Cli.Server;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary>`lydius issues` and `lydius issues show` (ADR 0030).</summary>
public sealed class IssuesCommandTests
{
    private const string Server = "https://lydius.test";

    private readonly FakeLydiusServer server = new();

    private static readonly Dictionary<string, string> Variables = new()
    {
        ["LYDIUS_SERVER_URL"] = Server,
        ["LYDIUS_TOKEN"] = "lyd_test",
    };

    [Fact]
    public async Task Lists_the_open_issues_of_the_main_branch()
    {
        server.Issues.Add(Issue(7, Severity.High, "csharp/sql-injection", "src/Db.cs", 42, isNew: true, message: "SQL built from `input`\nin a loop"));
        server.Issues.Add(Issue(8, Severity.Medium, "csharp/weak-hash", "src/Hash.cs", 3, endLine: 5));
        server.Issues.Add(Issue(9, Severity.Critical, "GHSA-aaaa-bbbb-cccc", "package-lock.json", null, kind: FindingKind.Sca));

        var (exitCode, output, _) = await RunAsync(["issues"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal((new Uri(Server), "lyd_test"), Assert.Single(server.Connections));
        Assert.Null(Assert.Single(server.IssueQueries).Branch);
        Assert.Contains("3 open issue(s) on main @ 0123456, analyzed 2026-12-04 16:00 UTC, quality gate passed.", output, StringComparison.Ordinal);
        Assert.Contains("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001", output, StringComparison.Ordinal);
        Assert.Contains("       7  High      csharp/sql-injection  src/Db.cs:42  (new)", output, StringComparison.Ordinal);
        Assert.Contains("          SQL built from `input` in a loop", output, StringComparison.Ordinal);
        Assert.Contains("       8  Medium    csharp/weak-hash  src/Hash.cs:3-5", output, StringComparison.Ordinal);
        Assert.Contains("       9  Critical  GHSA-aaaa-bbbb-cccc  package-lock.json", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Showing", output, StringComparison.Ordinal);
        Assert.Contains("Details and code: lydius issues show <id>", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Passes_the_filters_on()
    {
        var (exitCode, _, _) = await RunAsync(
        [
            "issues", "--branch", "feature/x", "--severity", "High", "Critical", "--kind", "Sast", "--rule", "csharp/sql-injection",
            "--path", "src/", "--new-only", "--limit", "20",
        ]);

        Assert.Equal(ExitCodes.Success, exitCode);
        var query = Assert.Single(server.IssueQueries);
        Assert.Equal("feature/x", query.Branch);
        Assert.Equal([Severity.High, Severity.Critical], query.Severities);
        Assert.Equal([FindingKind.Sast], query.Kinds);
        Assert.Equal(("csharp/sql-injection", "src/", true, 1, 20), (query.RuleId, query.Path, query.NewOnly, query.Page, query.PageSize));
        Assert.Equal(
            "branch=feature%2Fx&severity=High&severity=Critical&kind=Sast&ruleId=csharp%2Fsql-injection&path=src%2F&newOnly=true&page=1&pageSize=20",
            query.ToQueryString());
    }

    [Fact]
    public async Task Reads_pages_up_to_the_limit()
    {
        server.Issues.AddRange(Enumerable.Range(1, 250).Select(i => Issue(i, Severity.Low, "csharp/weak-hash", $"src/F{i}.cs", 1)));

        var (exitCode, output, _) = await RunAsync(["issues", "--limit", "210", "--json"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal([(1, 200), (2, 200)], server.IssueQueries.Select(q => (q.Page, q.PageSize)));
        var issues = JsonSerializer.Deserialize<ProjectIssuesResponse>(output, JsonSerializerOptions.Web)!;
        Assert.Equal((210, 250), (issues.Items.Count, issues.Total));
        Assert.Equal(210, issues.Items[^1].Id);
        Assert.Contains("\"severity\": \"Low\"", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_when_the_list_is_cut()
    {
        server.Issues.AddRange(Enumerable.Range(1, 5).Select(i => Issue(i, Severity.Low, "csharp/weak-hash", $"src/F{i}.cs", 1)));

        var (_, output, _) = await RunAsync(["issues", "-n", "2"]);

        Assert.Contains("Showing 2 of 5. Use --limit or the filters to see the others.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_one_issue_with_its_code()
    {
        server.IssueDetails[7] = new ProjectIssueDetail(
            Issue(7, Severity.High, "csharp/sql-injection", "src/Db.cs", 11, endLine: 12, isNew: true, message: "SQL built from input"),
            new CodeSnippet(9, "var a = 1;\nvar b = 2;\nvar sql = \"select \" + input;\ndb.Run(sql);\nreturn;"),
            [],
            server.IssueAnalysis,
            new Uri("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001/findings/7"));

        var (exitCode, output, _) = await RunAsync(["issues", "show", "7"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("Issue 7: High Sast · csharp/sql-injection (new)", output, StringComparison.Ordinal);
        Assert.Contains("Location: src/Db.cs:11-12", output, StringComparison.Ordinal);
        Assert.Contains("   9 | var a = 1;", output, StringComparison.Ordinal);
        Assert.Contains("> 11 | var sql = \"select \" + input;", output, StringComparison.Ordinal);
        Assert.Contains("> 12 | db.Run(sql);", output, StringComparison.Ordinal);
        Assert.Contains("  13 | return;", output, StringComparison.Ordinal);
        Assert.Contains("Rule: https://lydius.test/rules/csharp/sql-injection", output, StringComparison.Ordinal);
        Assert.Contains("Dashboard: https://lydius.test/analyses/01938000-0000-7000-8000-000000000001/findings/7", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_complexity_calculation_when_present()
    {
        server.IssueDetails[10] = new ProjectIssueDetail(
            Issue(10, Severity.Low, "csharp/cyclomatic-complexity", "src/Router.cs", 5, endLine: 6),
            new CodeSnippet(5, "void Route(int a)\n{\n  if (a > 0) { }\n  if (a > 1) { }\n}"),
            [],
            server.IssueAnalysis,
            new Uri("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001/findings/10"),
            Complexity: new ComplexityBreakdown(4, 2, [new("if", 7, 3), new("if", 8, 3), new("&&", 8, 12)]));

        var (exitCode, output, _) = await RunAsync(["issues", "show", "10"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("Complexity: 4 (max 2) = 1 base + 2 if + 1 &&", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_cognitive_complexity_calculation_with_weights()
    {
        server.IssueDetails[11] = new ProjectIssueDetail(
            Issue(11, Severity.Low, "csharp/cognitive-complexity", "src/Router.cs", 5, endLine: 6),
            new CodeSnippet(5, "void Route(int a, bool b)\n{\n  if (a > 0) { if (b) { } }\n}"),
            [],
            server.IssueAnalysis,
            new Uri("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001/findings/11"),
            Complexity: new ComplexityBreakdown(
                4,
                2,
                [new("if", 7, 3, 1), new("if", 7, 16, 2), new("&&", 7, 22, 1)],
                Base: 0,
                Calculation: "Cognitive"));

        var (exitCode, output, _) = await RunAsync(["issues", "show", "11"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("Cognitive complexity: 4 (max 2) = 2 if (+3) + 1 && (+1)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shows_how_a_vulnerable_package_gets_in()
    {
        server.IssueDetails[9] = new ProjectIssueDetail(
            Issue(9, Severity.Critical, "GHSA-aaaa-bbbb-cccc", "package-lock.json", null, kind: FindingKind.Sca),
            null,
            [[new PackageRef("express", "4.0.0"), new PackageRef("qs", "1.0.0")]],
            server.IssueAnalysis,
            new Uri("https://lydius.test/analyses/01938000-0000-7000-8000-000000000001/findings/9"));

        var (exitCode, output, _) = await RunAsync(["issues", "show", "9", "--json"]);
        var (_, text, _) = await RunAsync(["issues", "show", "9"]);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal("qs", JsonSerializer.Deserialize<ProjectIssueDetail>(output, JsonSerializerOptions.Web)!.DependencyPaths[0][1].Name);
        Assert.Contains("  express@4.0.0 > qs@1.0.0", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_issue_exits_with_error_code()
    {
        var (exitCode, _, error) = await RunAsync(["issues", "show", "404"]);

        Assert.Equal(ExitCodes.Error, exitCode);
        Assert.Contains("error: ", error, StringComparison.Ordinal);
        Assert.Contains("no issue 404", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Needs_a_server_and_a_token()
    {
        var (noServer, _, serverError) = await RunAsync(["issues"], []);
        var (noToken, _, tokenError) = await RunAsync(["issues"], new() { ["LYDIUS_SERVER_URL"] = Server });

        Assert.Equal((ExitCodes.Error, ExitCodes.Error), (noServer, noToken));
        Assert.Contains("no Lydius server configured", serverError, StringComparison.Ordinal);
        Assert.Contains("no project token", tokenError, StringComparison.Ordinal);
        Assert.Empty(server.Connections);
    }

    [Fact]
    public async Task Server_problem_details_are_shown_as_their_detail()
    {
        var handler = new FakeHttpHandler().Map("/api/project/issues", () => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
                """{"type":"about:blank","title":"No analysis yet","status":404,"detail":"Branch 'feature/x' has no analysis yet."}""",
                System.Text.Encoding.UTF8,
                "application/problem+json"),
        });
        var client = new LydiusApiClient(new HttpClient(handler) { BaseAddress = new Uri(Server + "/") });
        var environment = new CliEnvironment(_ => null, (_, _) => client, _ => new FakeGitHub(), _ => new FakeGitLab(), _ => new FakeAzureDevOps());

        var (exitCode, _, error) = await RunAsync(["issues", "--server", Server, "--token", "t", "--branch", "feature/x"], environment: environment);
        var (oldServer, _, oldError) = await RunAsync(["issues", "show", "1", "--server", Server, "--token", "t"], environment: environment);

        Assert.Equal((ExitCodes.Error, ExitCodes.Error), (exitCode, oldServer));
        Assert.Contains(
            "error: The Lydius server answered 404 Not Found to the issues request. Branch 'feature/x' has no analysis yet.", error, StringComparison.Ordinal);
        Assert.Contains("The server may be older than this CLI.", oldError, StringComparison.Ordinal);
    }

    private static ProjectIssue Issue(
        long id,
        Severity severity,
        string ruleId,
        string path,
        int? line,
        int? endLine = null,
        bool isNew = false,
        FindingKind kind = FindingKind.Sast,
        string message = "Message") =>
        new(id, new string('a', 64), ruleId, kind, severity, path, line, endLine, message, $"https://lydius.test/rules/{ruleId}", isNew);

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(
        string[] args, Dictionary<string, string>? variables = null, CliEnvironment? environment = null)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };

        var exitCode = await LydiusCommandLine.InvokeAsync(
            args, configuration, environment ?? server.Environment(variables ?? Variables), TestContext.Current.CancellationToken);

        return (exitCode, output.ToString(), error.ToString());
    }
}
