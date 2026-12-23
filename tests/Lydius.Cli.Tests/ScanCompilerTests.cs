using System.CommandLine;
using System.Diagnostics;
using Lydius.Core.Findings;

namespace Lydius.Cli.Tests;

/// <summary><c>lydius scan</c> on a C# project the compiler warns about (ADR 0081).</summary>
public sealed class ScanCompilerTests : IDisposable
{
    private readonly FakeLydiusServer server = new();
    private readonly string repo = Directory.CreateTempSubdirectory("lydius-scan-compiler-").FullName;

    public void Dispose() => Directory.Delete(repo, recursive: true);

    [Fact]
    public async Task Uploads_the_compilers_warnings_with_their_code()
    {
        await WriteProjectAsync();

        var (exitCode, output) = await ScanAsync();

        Assert.Equal(ExitCodes.Success, exitCode);
        var finding = Assert.Single(CompilerFindings());
        Assert.Equal(("compiler/CS0162", "Code.cs", 6, Severity.Low, FindingKind.Sast), (finding.RuleId, finding.FilePath, finding.Line, finding.Severity, finding.Kind));
        Assert.Contains("return 2;", finding.Snippet!.Text, StringComparison.Ordinal);
        Assert.Contains("The C# compiler reported 1 error(s) and warning(s).", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_them_out_with_no_compiler_or_when_the_project_turned_the_rule_off()
    {
        await WriteProjectAsync();

        var (_, output) = await ScanAsync("--no-compiler");
        Assert.Empty(CompilerFindings());
        Assert.DoesNotContain("The C# compiler", output, StringComparison.Ordinal);

        server.Uploads.Clear();
        server.DisabledRules.Add("compiler/CS0162");
        await ScanAsync();
        Assert.Empty(CompilerFindings());
    }

    private List<Lydius.Core.Contracts.UploadedFinding> CompilerFindings() =>
        [.. Assert.Single(server.Uploads).Findings.Where(f => f.RuleId.StartsWith("compiler/", StringComparison.Ordinal))];

    private async Task WriteProjectAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(
            Path.Combine(repo, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>",
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(repo, "Code.cs"),
            """
            public static class Code
            {
                public static int Size()
                {
                    return 1;
                    return 2;
                }
            }
            """,
            ct);
        using var restore = Process.Start(new ProcessStartInfo("dotnet", ["restore"]) { WorkingDirectory = repo, RedirectStandardOutput = true })!;
        var output = await restore.StandardOutput.ReadToEndAsync(ct);
        await restore.WaitForExitAsync(ct);
        Assert.True(restore.ExitCode == 0, output);
    }

    private async Task<(int ExitCode, string Output)> ScanAsync(params string[] extra)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        string[] args = ["scan", "--path", repo, "--server", "https://lydius.test", "--token", "lyd_test", "--branch", "main", "--commit", "abc1234", "--no-coverage", .. extra];
        var exitCode = await LydiusCommandLine.InvokeAsync(
            args, new InvocationConfiguration { Output = output, Error = error }, server.Environment(), TestContext.Current.CancellationToken);
        return (exitCode, output.ToString());
    }
}
