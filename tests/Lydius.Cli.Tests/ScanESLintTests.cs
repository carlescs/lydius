using System.CommandLine;
using System.Text.Json;
using Lydius.Core.Findings;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> with ESLint reports (ADR 0064).</summary>
public sealed class ScanESLintTests : IDisposable
{
    private const string Server = "https://lydius.test";

    private readonly FakeLydiusServer server = new();
    private readonly string repo = Directory.CreateTempSubdirectory("lydius-scan-eslint-").FullName;

    public ScanESLintTests()
    {
        Write("web/app.js", "var a = 1;\nconsole.log(b);\n");
        Write("web/other.js", "debugger;\n");
    }

    public void Dispose() => Directory.Delete(repo, recursive: true);

    [Fact]
    public async Task Uploads_the_messages_of_the_reports_it_finds_by_their_usual_names()
    {
        WriteReport("web/eslint-report.json", ("web/app.js", "no-undef", 2, 2), ("web/app.js", "no-var", 1, 1));

        var (exitCode, output, _) = await RunAsync(Scan());

        Assert.Equal(ExitCodes.Success, exitCode);
        var findings = Assert.Single(server.Uploads).Findings.Where(f => f.RuleId.StartsWith("eslint/", StringComparison.Ordinal)).ToList();
        Assert.Equal(
            [("eslint/no-undef", Severity.Medium, 2), ("eslint/no-var", Severity.Low, 1)],
            findings.Select(f => (f.RuleId, f.Severity, f.Line!.Value)));
        Assert.All(findings, f => Assert.Equal(("web/app.js", FindingKind.Sast), (f.FilePath, f.Kind)));
        Assert.Contains("console.log(b);", findings[0].Snippet!.Text, StringComparison.Ordinal);
        Assert.Contains("Read 1 ESLint report(s): web/eslint-report.json. 2 message(s) in 1 file(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reads_the_reports_named_and_honors_the_projects_rules_and_exclusions()
    {
        WriteReport("out/lint.json", ("web/app.js", "no-undef", 2, 2), ("web/app.js", "no-var", 1, 1), ("web/other.js", "no-debugger", 2, 1));
        WriteReport("eslint-report.json", ("web/app.js", "eqeqeq", 2, 1));
        server.DisabledRules.Add("eslint/no-var");
        server.AnalysisExclusions.Add("web/other.js");

        var (_, output, error) = await RunAsync(Scan("--eslint", "out/*.json", "--eslint", "missing.json"));

        Assert.Equal(["eslint/no-undef"], Assert.Single(server.Uploads).Findings.Select(f => f.RuleId).Where(r => r.StartsWith("eslint/", StringComparison.Ordinal)));
        Assert.Contains("Read 1 ESLint report(s): out/lint.json. 2 message(s) in 1 file(s) (1 file(s) not in this repository or excluded).", output, StringComparison.Ordinal);
        Assert.Contains("warning: --eslint missing.json matched no file.", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reads_no_report_with_no_eslint()
    {
        WriteReport("eslint-report.json", ("web/app.js", "no-undef", 2, 2));

        var (_, output, _) = await RunAsync(Scan("--no-eslint"));

        Assert.DoesNotContain(Assert.Single(server.Uploads).Findings, f => f.RuleId.StartsWith("eslint/", StringComparison.Ordinal));
        Assert.DoesNotContain("ESLint report", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Warns_about_files_that_are_not_eslint_reports()
    {
        Write("eslint-report.json", "{}");

        var (exitCode, _, error) = await RunAsync(Scan());

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("warning: ESLint report eslint-report.json: not an ESLint report", error, StringComparison.Ordinal);
    }

    private void WriteReport(string path, params (string File, string Rule, int Severity, int Line)[] messages) =>
        Write(path, JsonSerializer.Serialize(messages.GroupBy(m => m.File).Select(g => new
        {
            filePath = Path.Combine(repo, g.Key),
            messages = g.Select(m => new { ruleId = m.Rule, severity = m.Severity, message = $"{m.Rule} message", line = m.Line, column = 1 }),
        })));

    private void Write(string relative, string content)
    {
        var path = Path.Combine(repo, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private string[] Scan(params string[] extra) =>
        ["scan", "--path", repo, "--server", Server, "--token", "lyd_test", "--branch", "main", "--commit", "abc1234", "--no-coverage", .. extra];

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var configuration = new InvocationConfiguration { Output = output, Error = error };
        var exitCode = await LydiusCommandLine.InvokeAsync(args, configuration, server.Environment(), TestContext.Current.CancellationToken);
        return (exitCode, output.ToString(), error.ToString());
    }
}
