using System.Text.Json;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.ESLint.Tests;

public sealed class ESLintAnalyzerTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lydius-eslint-").FullName;

    public ESLintAnalyzerTests()
    {
        Write("src/app.ts", "const unused = 1;\nexport function run(a: any) {\n  return eval(a);\n}\n");
        Write("src/other.js", "var x = 1;\nvar x = 2;\n");
        Write("dist/bundle.js", "var y;\n");
        Write(".gitignore", "dist/\n");
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public async Task Reads_messages_as_findings()
    {
        var report = WriteReport("eslint-report.json", Array(
            File(Full("src/app.ts"),
                Message("no-unused-vars", 2, "'unused' is assigned a value but never used.", 1, 7, 1, 13),
                Message("@typescript-eslint/no-explicit-any", 1, "Unexpected any. Specify a different type.", 2, 24, 2, 27))));

        var result = await ScanAsync(report);

        Assert.Empty(result.Problems);
        Assert.Equal([new ESLintReportRead("eslint-report.json", 1, 0)], result.Reports);
        Assert.Collection(
            result.Findings,
            f =>
            {
                Assert.Equal("eslint/no-unused-vars", f.RuleId);
                Assert.Equal(FindingKind.Sast, f.Kind);
                Assert.Equal(Severity.Medium, f.Severity);
                Assert.Equal("'unused' is assigned a value but never used.", f.Message);
                Assert.Equal(new SourceLocation("src/app.ts", 1, 1), f.Location);
                Assert.Equal(new Uri("https://eslint.org/docs/latest/rules/no-unused-vars"), f.HelpUri);
            },
            f =>
            {
                Assert.Equal("eslint/@typescript-eslint/no-explicit-any", f.RuleId);
                Assert.Equal(Severity.Low, f.Severity);
                Assert.Equal(new Uri("https://typescript-eslint.io/rules/no-explicit-any"), f.HelpUri);
            });
    }

    [Fact]
    public async Task Reads_json_with_metadata_and_its_docs_links()
    {
        var report = WriteReport("eslint.json", new Dictionary<string, object>
        {
            ["results"] = Array(File(Full("src/app.ts"), Message("security/detect-eval-with-expression", 2, "eval with argument of type Identifier", 3, 10, 3, 17))),
            ["metadata"] = new Dictionary<string, object>
            {
                ["rulesMeta"] = new Dictionary<string, object>
                {
                    ["security/detect-eval-with-expression"] = new { docs = new { url = "https://example.org/rules/detect-eval" } },
                    ["unicorn/x"] = new { docs = new { url = "javascript:alert(1)" } },
                },
            },
        });

        var finding = Assert.Single((await ScanAsync(report)).Findings);
        Assert.Equal("eslint/security/detect-eval-with-expression", finding.RuleId);
        Assert.Equal(new Uri("https://example.org/rules/detect-eval"), finding.HelpUri);
        Assert.Null(ESLintAnalyzer.HelpUriFor("unicorn/x", new Dictionary<string, ESLintRuleMeta> { ["unicorn/x"] = new("javascript:alert(1)") }));
    }

    [Fact]
    public async Task Fingerprints_follow_the_code_not_the_line()
    {
        var before = (await ScanAsync(WriteReport("a.json", Array(File(Full("src/app.ts"), Message("no-eval", 2, "eval can be harmful.", 3, 10, 3, 17)))))).Findings;
        Write("src/app.ts", "// a comment\n\nconst unused = 1;\nexport function run(a: any) {\n  return eval(a);\n}\n");
        var after = (await ScanAsync(WriteReport("b.json", Array(File(Full("src/app.ts"), Message("no-eval", 2, "eval can be harmful.", 5, 10, 5, 17)))))).Findings;

        Assert.Equal(Assert.Single(before).Fingerprint, Assert.Single(after).Fingerprint);
    }

    [Fact]
    public async Task Tells_apart_the_same_rule_on_different_code()
    {
        var report = WriteReport("eslint-report.json", Array(File(Full("src/other.js"),
            Message("no-var", 2, "Unexpected var, use let or const instead.", 1, 1, 1, 11),
            Message("no-var", 2, "Unexpected var, use let or const instead.", 2, 1, 2, 11),
            Message("no-var", 2, "Unexpected var, use let or const instead.", 2, 1, 2, 11))));

        var findings = (await ScanAsync(report)).Findings;

        Assert.Equal(2, findings.Count);
        Assert.NotEqual(findings[0].Fingerprint, findings[1].Fingerprint);
    }

    [Fact]
    public async Task Leaves_out_files_outside_the_repository_ignored_or_excluded_and_counts_parse_errors()
    {
        var report = WriteReport("eslint-report.json", Array(
            File("/elsewhere/lib.js", Message("no-undef", 2, "'z' is not defined.", 1, 1, 1, 2)),
            File(Full("dist/bundle.js"), Message("no-undef", 2, "'y' is not defined.", 1, 5, 1, 6)),
            File(Full("src/other.js"), Message("no-var", 2, "Unexpected var.", 1, 1, 1, 11)),
            File(Full("src/app.ts"), new { ruleId = (string?)null, severity = 2, message = "Parsing error: Unexpected token", line = 1, column = 1, fatal = true }),
            File(Full("src/app.ts"))));

        var result = await ScanAsync(report, new AnalyzerOptions { Exclude = ["src/other.js"] });

        Assert.Empty(result.Findings);
        Assert.Equal(1, result.ParseErrors);
        Assert.Equal([new ESLintReportRead("eslint-report.json", 1, 3)], result.Reports);
    }

    [Fact]
    public async Task Matches_paths_written_on_another_machine()
    {
        var report = WriteReport("eslint-report.json", Array(File("/builds/team/repo/src/other.js", Message("no-var", 2, "Unexpected var.", 1, 1, 1, 11))));

        Assert.Equal("src/other.js", Assert.Single((await ScanAsync(report)).Findings).Location.FilePath);
    }

    [Theory]
    [InlineData("{ \"not\": \"eslint\" }")]
    [InlineData("[{ \"filePath\": \"a.js\" }]")]
    [InlineData("not json")]
    public async Task Reports_files_that_are_not_eslint_reports(string content)
    {
        Write("eslint-report.json", content);

        var result = await ScanAsync(Full("eslint-report.json"));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Reports);
        Assert.StartsWith("eslint-report.json: not ", Assert.Single(result.Problems), StringComparison.Ordinal);
    }

    private Task<ESLintResult> ScanAsync(string report, AnalyzerOptions? options = null) =>
        new ESLintAnalyzer([report]).ScanAsync(new Workspace(root), options ?? AnalyzerOptions.Default, TestContext.Current.CancellationToken);

    private static object[] Array(params object[] items) => items;

    private static object File(string path, params object[] messages) => new { filePath = path, messages, errorCount = messages.Length };

    private static object Message(string rule, int severity, string message, int line, int column, int endLine, int endColumn) =>
        new { ruleId = rule, severity, message, line, column, endLine, endColumn, nodeType = "Identifier" };

    private string Full(string relative) => Path.Combine(root, relative);

    private string WriteReport(string name, object report)
    {
        Write(name, JsonSerializer.Serialize(report));
        return Full(name);
    }

    private void Write(string relative, string content)
    {
        var path = Full(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
    }
}
