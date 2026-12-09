using Lydius.Core.Analysis;
using Lydius.Testing;

namespace Lydius.Coverage.Tests;

public sealed class CoverageReaderTests : IDisposable
{
    private static readonly Workspace Repo = new(TestPaths.Fixture("coverage", "repo"));

    private readonly string temp = Directory.CreateTempSubdirectory("lydius-coverage-").FullName;

    public void Dispose() => Directory.Delete(temp, recursive: true);

    private static string Report(string name) => TestPaths.Fixture("coverage", "reports", name);

    private static Task<CoverageResult> ReadAsync(params string[] reports) =>
        CoverageReader.ReadAsync(Repo, AnalyzerOptions.Default, reports, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Matches_report_files_to_the_repository_and_counts_what_matched_nothing()
    {
        var result = await ReadAsync(Report("coverage.cobertura.xml"));

        var file = Assert.Single(result.Files);
        Assert.Equal("src/Calc/Calculator.cs", file.Path);
        Assert.Equal((6, 4, 2, 1), (file.CoverableLines, file.CoveredLines, file.Branches, file.CoveredBranches));
        var report = Assert.Single(result.Reports);
        Assert.Equal((CoverageFormat.Cobertura, 1, 1), (report.Format, report.Files, report.Unmatched));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public async Task Merges_every_report()
    {
        var result = await ReadAsync(Report("coverage.cobertura.xml"), Report("lcov.info"), Report("coverage.opencover.xml"));

        Assert.Equal(["src/Calc/Calculator.cs", "web/math.ts"], result.Files.Select(f => f.Path));
        var calculator = result.Files[0];
        Assert.Equal(
            new Dictionary<int, LineCoverage>
            {
                [7] = new(4),
                [12] = new(3, 2, 2),
                [13] = new(2),
                [15] = new(1),
                [18] = new(2),
                [20] = new(0),
                [23] = new(0),
            },
            calculator.Lines.ToDictionary());
        Assert.Equal((11, 8, 4, 3), (result.CoverableLines, result.CoveredLines, result.Branches, result.CoveredBranches));
    }

    [Fact]
    public async Task Leaves_out_excluded_files()
    {
        var result = await CoverageReader.ReadAsync(
            Repo, new AnalyzerOptions { Exclude = ["web/**"] }, [Report("lcov.info")], TestContext.Current.CancellationToken);

        Assert.Empty(result.Files);
        Assert.Equal(1, Assert.Single(result.Reports).Unmatched);
    }

    [Fact]
    public async Task Reports_files_that_are_no_coverage_report_as_problems()
    {
        var other = Path.Combine(temp, "coverage.xml");
        await File.WriteAllTextAsync(other, "<report name=\"jacoco\"/>", TestContext.Current.CancellationToken);
        var broken = Path.Combine(temp, "broken.xml");
        await File.WriteAllTextAsync(broken, "<CoverageSession><Modules>", TestContext.Current.CancellationToken);

        var result = await ReadAsync(other, broken, Path.Combine(temp, "missing.info"));

        Assert.Empty(result.Files);
        Assert.Equal(3, result.Problems.Count);
        Assert.Contains("not a coverage report", result.Problems[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Discovers_reports_by_their_usual_names_also_where_git_ignores_them()
    {
        Directory.CreateDirectory(Path.Combine(temp, "tests", "TestResults", "abc"));
        Directory.CreateDirectory(Path.Combine(temp, "web", "coverage"));
        Directory.CreateDirectory(Path.Combine(temp, "web", "node_modules", "pkg", "coverage"));
        Directory.CreateDirectory(Path.Combine(temp, "samples"));
        File.WriteAllText(Path.Combine(temp, ".gitignore"), "TestResults/\ncoverage/\n");
        File.WriteAllText(Path.Combine(temp, "tests", "TestResults", "abc", "coverage.cobertura.xml"), "");
        File.WriteAllText(Path.Combine(temp, "web", "coverage", "lcov.info"), "");
        File.WriteAllText(Path.Combine(temp, "web", "coverage", "coverage-final.json"), "");
        File.WriteAllText(Path.Combine(temp, "web", "node_modules", "pkg", "coverage", "lcov.info"), "");
        File.WriteAllText(Path.Combine(temp, "samples", "lcov.info"), "");

        var found = CoverageReportFinder.Discover(new Workspace(temp), new AnalyzerOptions { Exclude = ["samples/**"] });

        Assert.Equal(
            ["tests/TestResults/abc/coverage.cobertura.xml", "web/coverage/lcov.info"],
            found.Select(f => Path.GetRelativePath(temp, f).Replace('\\', '/')));
    }

    [Fact]
    public void Finds_reports_by_path_and_glob_and_lists_patterns_that_match_nothing()
    {
        Directory.CreateDirectory(Path.Combine(temp, "a", "TestResults", "1"));
        Directory.CreateDirectory(Path.Combine(temp, "b", "TestResults", "2"));
        File.WriteAllText(Path.Combine(temp, "a", "TestResults", "1", "cov.xml"), "");
        File.WriteAllText(Path.Combine(temp, "b", "TestResults", "2", "cov.xml"), "");
        File.WriteAllText(Path.Combine(temp, "lcov.info"), "");

        var found = CoverageReportFinder.Find(
            new Workspace(temp), ["**/TestResults/**/*.xml", "lcov.info", Path.Combine(temp, "lcov.info"), "nothing/*.info"], out var unmatched);

        Assert.Equal(
            ["a/TestResults/1/cov.xml", "b/TestResults/2/cov.xml", "lcov.info"],
            found.Select(f => Path.GetRelativePath(temp, f).Replace('\\', '/')));
        Assert.Equal(["nothing/*.info"], unmatched);
    }
}
