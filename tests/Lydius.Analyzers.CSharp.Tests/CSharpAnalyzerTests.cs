using System.Diagnostics;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>The whole analyzer on a copy of <c>tests/fixtures/csharp/vulnerable-app</c>, loaded with MSBuild.</summary>
public sealed class CSharpAnalyzerTests : IDisposable
{
    /// <summary>An event nothing raises: only reported when the project is restored (ADR 0080).</summary>
    private const string CompilerWarning = "compiler/CS0067";

    private static readonly (string File, string Rule, Severity Severity)[] Expected =
    [
        ("Async/Disposal.cs", "csharp/disposed-object-returned", Severity.Medium),
        ("Async/Disposal.cs", "csharp/task-outlives-using", Severity.Medium),
        ("Async/Disposal.cs", "csharp/use-after-dispose", Severity.Medium),
        ("Async/Disposal.cs", "csharp/missing-suppress-finalize", Severity.Low),
        ("Async/Disposal.cs", "csharp/missing-base-dispose", Severity.Low),
        ("Async/Jobs.cs", "csharp/low-cohesion", Severity.Low),
        ("Async/Jobs.cs", "csharp/undisposed-field", Severity.Low),
        ("Async/Jobs.cs", "csharp/async-void", Severity.Medium),
        ("Async/Jobs.cs", "csharp/sync-over-async", Severity.Medium),
        ("Async/Jobs.cs", "csharp/unobserved-task", Severity.Low),
        ("Async/Jobs.cs", "csharp/undisposed-local", Severity.Low),
        ("Data/Expressions.cs", "csharp/code-injection", Severity.High),
        ("Data/OrderRepository.cs", "csharp/sql-injection", Severity.High),
        ("Data/OrderRepository.cs", "csharp/sql-injection", Severity.High),
        ("Jobs/Notifications.cs", CompilerWarning, Severity.Low),
        ("Jobs/Notifications.cs", "csharp/async-void", Severity.Medium),
        ("Jobs/Notifications.cs", "csharp/async-void", Severity.Medium),
        ("Legacy/SessionStore.cs", "csharp/binary-formatter", Severity.Critical),
        ("Memory/Buffers.cs", "csharp/unbounded-stackalloc", Severity.Medium),
        ("Memory/Buffers.cs", "csharp/unbounded-stackalloc", Severity.Medium),
        ("Net/Clients.cs", "csharp/tls-validation-disabled", Severity.High),
        ("Net/Clients.cs", "csharp/tls-validation-disabled", Severity.High),
        ("Quality/Router.cs", "csharp/cyclomatic-complexity", Severity.Low),
        ("Quality/Router.cs", "csharp/nested-ternary", Severity.Low),
        ("Security/Ciphers.cs", "csharp/weak-cipher", Severity.High),
        ("Security/Ciphers.cs", "csharp/weak-cipher", Severity.Medium),
        ("Security/Credentials.cs", "csharp/low-cohesion", Severity.Low),
        ("Security/Credentials.cs", "csharp/hardcoded-credential", Severity.High),
        ("Security/Credentials.cs", "csharp/hardcoded-credential", Severity.High),
        ("Security/Credentials.cs", "csharp/hardcoded-credential", Severity.High),
        ("Security/Credentials.cs", "csharp/hardcoded-credential", Severity.Low),
        ("Security/Hashing.cs", "csharp/weak-hash", Severity.Medium),
        ("Security/Hashing.cs", "csharp/weak-hash", Severity.Medium),
        ("Security/Tokens.cs", "csharp/insecure-random", Severity.Medium),
        ("Text/Search.cs", "csharp/regex-dos", Severity.Medium),
        ("Text/Search.cs", "csharp/regex-dos", Severity.Medium),
        ("Text/Search.cs", "csharp/null-dereference", Severity.Low),
        ("Tools/Shell.cs", "csharp/command-injection", Severity.High),
        ("Tools/Shell.cs", "csharp/command-injection", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/xss", Severity.High),
        ("Web/Endpoints.cs", "csharp/xss", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/csrf-disabled", Severity.High),
        ("Web/Endpoints.cs", "csharp/path-traversal", Severity.High),
        ("Web/Endpoints.cs", "csharp/path-traversal", Severity.High),
        ("Web/Endpoints.cs", "csharp/unrestricted-file-upload", Severity.High),
        ("Web/Endpoints.cs", "csharp/ssrf", Severity.High),
        ("Web/Endpoints.cs", "csharp/ssrf", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/request-size-limit-disabled", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/csrf-disabled", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/input-validation-disabled", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/permissive-cors", Severity.High),
        ("Web/Endpoints.cs", "csharp/permissive-cors", Severity.Medium),
        ("Web/Endpoints.cs", "csharp/sensitive-data-exposure", Severity.Medium),
        ("Xml/Import.cs", "csharp/xxe", Severity.High),
        ("Xml/Import.cs", "csharp/xxe", Severity.Medium),
    ];

    private static readonly int ExpectedWithoutCompiler = Expected.Count(e => e.Rule != CompilerWarning);

    private readonly string root = Directory.CreateTempSubdirectory("lydius-csharp-").FullName;

    [Fact]
    public async Task Finds_each_rules_problems_in_a_restored_project()
    {
        CopyFixture();
        await RestoreAsync();

        var result = await ScanAsync();

        Assert.Equal(LoadMode.MSBuild, result.Mode);
        Assert.Equal(1, result.ProjectCount);
        Assert.Empty(result.Problems);
        Assert.Equal(Expected, result.Findings.Select(f => (f.Location.FilePath, f.RuleId, f.Severity)));
        Assert.Equal(1, result.Allowed);

        // 20 files: Reports.Designer.cs is skipped by name and Migration.cs by its <auto-generated> header.
        Assert.Equal(18, result.FileCount);
    }

    [Fact]
    public async Task Unrestored_projects_still_load_but_are_reported()
    {
        CopyFixture();

        var result = await ScanAsync();

        Assert.Equal(LoadMode.MSBuild, result.Mode);
        Assert.Equal(ExpectedWithoutCompiler, result.Findings.Count);
        Assert.Contains(result.Problems, p => p.Contains("VulnerableApp.csproj is not restored", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_solution_every_project_is_loaded_and_stray_files_are_skipped()
    {
        CopyFixture();
        File.Delete(Path.Combine(root, "VulnerableApp.slnx"));
        // Not part of any project (outside the project directory): not analyzed when projects load.
        Write("../stray.cs", "class Stray { public byte[] H(byte[] b) => System.Security.Cryptography.MD5.HashData(b); }");
        Write(".gitignore", "Legacy/\n");
        await RestoreAsync();

        var result = await ScanAsync();

        Assert.Equal(1, result.ProjectCount);
        Assert.DoesNotContain(result.Findings, f => f.Location.FilePath.StartsWith("Legacy/", StringComparison.Ordinal));
        Assert.Equal(Expected.Length - 1, result.Findings.Count);
    }

    [Fact]
    public async Task Solution_option_picks_the_project_to_load()
    {
        CopyFixture();
        Directory.CreateDirectory(Path.Combine(root, "other"));
        File.Move(Path.Combine(root, "VulnerableApp.slnx"), Path.Combine(root, "other", "Moved.slnx"));
        await File.WriteAllTextAsync(
            Path.Combine(root, "other", "Moved.slnx"),
            "<Solution><Project Path=\"../VulnerableApp.csproj\" /></Solution>", TestContext.Current.CancellationToken);

        var result = await new CSharpAnalyzer(TestRules.All, "other/Moved.slnx").ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        Assert.Equal((LoadMode.MSBuild, 1), (result.Mode, result.ProjectCount));
        Assert.Equal(ExpectedWithoutCompiler, result.Findings.Count);
    }

    [Fact]
    public async Task Falls_back_to_source_only_when_msbuild_cannot_load()
    {
        CopyFixture();
        await File.WriteAllTextAsync(Path.Combine(root, "VulnerableApp.csproj"), "<Project><this is not xml",
            TestContext.Current.CancellationToken);

        var result = await ScanAsync();

        Assert.Equal(LoadMode.SourceOnly, result.Mode);
        Assert.NotEmpty(result.Problems);
        Assert.Equal(Expected.Select(e => e.Rule).Where(r => r != CompilerWarning).Order(), result.Findings.Select(f => f.RuleId).Order());
    }

    [Fact]
    public async Task Files_outside_the_loaded_projects_are_still_analyzed()
    {
        CopyFixture("app");
        File.Delete(Path.Combine(root, "app", "VulnerableApp.slnx"));
        Write("tools/Broken.csproj", "<Project><this is not xml");
        Write("tools/Tool.cs", "namespace Tools; class Tool { public byte[] H(byte[] b) => System.Security.Cryptography.SHA1.HashData(b); }");

        var result = await ScanAsync();

        Assert.Equal((LoadMode.MSBuild, 1), (result.Mode, result.ProjectCount));
        Assert.Equal(ExpectedWithoutCompiler + 1, result.Findings.Count);
        Assert.Contains(result.Findings, f => f.Location.FilePath == "tools/Tool.cs" && f.RuleId == "csharp/weak-hash");
        Assert.Contains(result.Problems, p => p.Contains("belong to no loaded project", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Loose_files_without_projects_are_analyzed_source_only()
    {
        Write("script.cs", "namespace Scripts; class S { public byte[] H(byte[] b) => System.Security.Cryptography.SHA1.HashData(b); }");

        var result = await ScanAsync();

        Assert.Equal(LoadMode.SourceOnly, result.Mode);
        Assert.Equal(["csharp/weak-hash"], result.Findings.Select(f => f.RuleId));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public async Task No_csharp_files_means_nothing_to_do()
    {
        Write("README.md", "# docs");

        var result = await ScanAsync();

        Assert.Equal((LoadMode.None, 0, 0), (result.Mode, result.FileCount, result.Findings.Count));
    }

    public void Dispose()
    {
        Directory.Delete(root, recursive: true);
        var stray = Path.Combine(Path.GetDirectoryName(root)!, "stray.cs");
        if (File.Exists(stray))
        {
            File.Delete(stray);
        }
    }

    private Task<CSharpResult> ScanAsync() =>
        new CSharpAnalyzer(TestRules.All).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

    private void CopyFixture(string target = "")
    {
        var source = TestPaths.Fixture("csharp", "vulnerable-app");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            if (!relative.StartsWith("bin", StringComparison.Ordinal) && !relative.StartsWith("obj", StringComparison.Ordinal))
            {
                Write(Path.Combine(target, relative), File.ReadAllText(file));
            }
        }
    }

    private async Task RestoreAsync()
    {
        var start = new ProcessStartInfo("dotnet", ["restore", "VulnerableApp.csproj"])
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0, output);
    }

    private void Write(string relativePath, string content)
    {
        var path = Path.GetFullPath(Path.Combine(root, relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
