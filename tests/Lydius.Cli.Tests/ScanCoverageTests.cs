using System.CommandLine;
using Lydius.Core.Contracts;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> with coverage reports (ADR 0051).</summary>
public sealed class ScanCoverageTests : IDisposable
{
    private const string Server = "https://lydius.test";
    private static readonly string CoverageRepo = TestPaths.Fixture("coverage", "repo");

    private readonly FakeLydiusServer server = new();
    private readonly string temp = Directory.CreateTempSubdirectory("lydius-scan-coverage-").FullName;

    public void Dispose() => Directory.Delete(temp, recursive: true);

    private static string Report(string name) => TestPaths.Fixture("coverage", "reports", name);

    [Fact]
    public async Task Uploads_the_coverage_of_the_reports_named()
    {
        var (exitCode, output, _) = await RunAsync(Scan(
            CoverageRepo, "--coverage", Report("coverage.cobertura.xml"), Report("lcov.info"), "--coverage", Report("coverage.opencover.xml")));

        Assert.Equal(ExitCodes.Success, exitCode);
        var coverage = Assert.Single(server.Uploads).Coverage!;
        Assert.Null(coverage.ChangesSince);
        Assert.Equal(["src/Calc/Calculator.cs", "web/math.ts"], coverage.Files.Select(f => f.Path));
        Assert.Equal([[7, 4], [12, 3, 2, 2], [13, 2], [15, 1], [18, 2], [20, 0], [23, 0]], coverage.Files[0].Lines);
        Assert.All(coverage.Files, f => Assert.Null(f.ChangedLines));
        Assert.Contains("Read 3 coverage report(s)", output, StringComparison.Ordinal);
        Assert.Contains("72.7% of 11 lines, 75% of 4 branches covered in 2 file(s).", output, StringComparison.Ordinal);
        Assert.Contains("1 file(s) of the reports are not in this repository", output, StringComparison.Ordinal);
        Assert.Contains("Coverage: 72.7% of 11 line(s).", output, StringComparison.Ordinal);
        Assert.Equal(("main", null), Assert.Single(server.BaselineRequests));
    }

    [Fact]
    public async Task Finds_reports_with_the_usual_names_by_itself()
    {
        CopyDirectory(CoverageRepo, temp);
        Directory.CreateDirectory(Path.Combine(temp, "web", "coverage"));
        File.Copy(Report("lcov.info"), Path.Combine(temp, "web", "coverage", "lcov.info"));

        var (_, output, _) = await RunAsync(Scan(temp));

        Assert.Equal(["web/math.ts"], Assert.Single(server.Uploads).Coverage!.Files.Select(f => f.Path));
        Assert.Contains("web/coverage/lcov.info (LCOV)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_out_the_coverage_of_paths_the_project_excluded()
    {
        server.CoverageExclusions.Add("web/**");

        var (exitCode, output, _) = await RunAsync(Scan(
            CoverageRepo, "--coverage", Report("coverage.cobertura.xml"), Report("lcov.info")));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Equal(["src/Calc/Calculator.cs"], Assert.Single(server.Uploads).Coverage!.Files.Select(f => f.Path));
        Assert.Contains("Paths excluded from coverage for this project: web/**", output, StringComparison.Ordinal);
        Assert.Contains("Left 1 file(s) out of coverage (the project's coverage exclusions).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Finds_reports_under_paths_the_project_excluded_from_analysis()
    {
        CopyDirectory(CoverageRepo, temp);
        Directory.CreateDirectory(Path.Combine(temp, "tests", "coverage"));
        File.Copy(Report("lcov.info"), Path.Combine(temp, "tests", "coverage", "lcov.info"));
        server.AnalysisExclusions.Add("tests/**");

        var (_, output, _) = await RunAsync(Scan(temp));

        Assert.Equal(["web/math.ts"], Assert.Single(server.Uploads).Coverage!.Files.Select(f => f.Path));
        Assert.Contains("tests/coverage/lcov.info (LCOV)", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uploads_no_coverage_without_reports_or_with_no_coverage()
    {
        CopyDirectory(CoverageRepo, temp);
        var (_, output, _) = await RunAsync(Scan(temp));
        Assert.Null(server.Uploads[^1].Coverage);
        Assert.Contains("No coverage report found (pass --coverage to name one).", output, StringComparison.Ordinal);

        var (_, quiet, _) = await RunAsync(Scan(CoverageRepo, "--no-coverage", "--coverage", Report("lcov.info")));
        Assert.Null(server.Uploads[^1].Coverage);
        Assert.DoesNotContain("Coverage", quiet, StringComparison.Ordinal);
        Assert.DoesNotContain("coverage report", quiet, StringComparison.Ordinal);
        Assert.Empty(server.BaselineRequests); // no report, nothing to measure new code with
    }

    [Fact]
    public async Task Warns_about_patterns_and_reports_it_cannot_use()
    {
        var bad = Path.Combine(temp, "coverage.xml");
        await File.WriteAllTextAsync(bad, "<report/>", TestContext.Current.CancellationToken);

        var (exitCode, _, error) = await RunAsync(Scan(CoverageRepo, "--coverage", "nothing/**/*.info", "--coverage", bad));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Null(Assert.Single(server.Uploads).Coverage);
        Assert.Contains("warning: --coverage nothing/**/*.info matched no file.", error, StringComparison.Ordinal);
        Assert.Contains("not a coverage report Lydius reads", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sends_the_lines_changed_since_the_baseline()
    {
        using var repo = await GitRepository.CreateAsync("main");
        var file = Path.Combine(repo.Path, "src", "a.ts");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllLinesAsync(file, ["one", "two", "three"], TestContext.Current.CancellationToken);
        await CommitAsync(repo, "a.ts");
        var baseline = await repo.GitAsync("rev-parse", "HEAD");

        // Line 2 changes and lines 4-5 are added, partly committed and partly in the working tree.
        await File.WriteAllLinesAsync(file, ["one", "TWO", "three", "four"], TestContext.Current.CancellationToken);
        await CommitAsync(repo, "more");
        await File.AppendAllLinesAsync(file, ["five"], TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(repo.Path, "coverage"));
        await File.WriteAllTextAsync(
            Path.Combine(repo.Path, "coverage", "lcov.info"),
            "SF:src/a.ts\nDA:1,1\nDA:2,0\nDA:3,1\nDA:4,1\nDA:5,0\nend_of_record\n",
            TestContext.Current.CancellationToken);
        server.Baseline = new ProjectBaselineResponse(Guid.NewGuid(), "main", baseline);

        var (_, output, _) = await RunAsync(Scan(repo.Path, "--branch", "feature", "--commit", "abcdef1"));

        var coverage = Assert.Single(server.Uploads).Coverage!;
        Assert.Equal(baseline, coverage.ChangesSince);
        Assert.Equal([2, 4, 5], Assert.Single(coverage.Files).ChangedLines);
        Assert.Contains($"Coverage on new code: lines changed since {baseline[..7]} (main) in 1 file(s).", output, StringComparison.Ordinal);
        Assert.Contains("Coverage: 60% of 5 line(s); new code: 33.3% of 3 line(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Goes_without_new_code_when_the_baseline_commit_is_not_in_the_clone()
    {
        using var repo = await GitRepository.CreateAsync("main");
        await File.WriteAllTextAsync(Path.Combine(repo.Path, "lcov.info"), "SF:README.md\nDA:1,1\nend_of_record\n", TestContext.Current.CancellationToken);
        server.Baseline = new ProjectBaselineResponse(Guid.NewGuid(), "main", new string('d', 40));

        var (exitCode, _, error) = await RunAsync(Scan(repo.Path, "--branch", "main", "--commit", "abcdef1"));

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Null(Assert.Single(server.Uploads).Coverage!.ChangesSince);
        Assert.Contains("warning: coverage on new code is not measured: the baseline's commit ddddddd is not in this clone", error, StringComparison.Ordinal);
    }

    private static async Task CommitAsync(GitRepository repo, string message)
    {
        await repo.GitAsync("add", ".");
        await repo.GitAsync("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", message);
    }

    private static void CopyDirectory(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    private static string[] Scan(string path, params string[] extra) =>
        extra.Contains("--branch")
            ? ["scan", "--path", path, "--server", Server, "--token", "lyd_test", .. extra]
            : ["scan", "--path", path, "--server", Server, "--token", "lyd_test", "--branch", "main", "--commit", "abc1234", .. extra];

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };
        var exitCode = await LydiusCommandLine.InvokeAsync(args, configuration, server.Environment(), TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
