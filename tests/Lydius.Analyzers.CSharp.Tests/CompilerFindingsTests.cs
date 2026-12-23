using System.Diagnostics;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>The compiler's errors and warnings as findings (ADR 0080), on small projects loaded with MSBuild.</summary>
public sealed class CompilerFindingsTests : IDisposable
{
    private const string Problems = """
        namespace App;

        public class Orders
        {
            [System.Obsolete("Use Load.")]
            public static void Read() { }

            public static string? Find(int id) => id > 0 ? "x" : null;

            public static void Run()
            {
                Read();
                string name = null;
                System.Console.WriteLine(name);
            }
        }
        """;

    private readonly string root = Directory.CreateTempSubdirectory("lydius-compiler-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public async Task Warnings_are_low_code_issues_where_the_compiler_reports_them()
    {
        await WriteProjectAsync("App");
        Write("App/Orders.cs", Problems);

        var result = await ScanAsync();

        Assert.Empty(result.Problems);
        Assert.Equal(
            [("compiler/CS0618", 12), ("compiler/CS8600", 13)],
            result.Findings.Select(f => (f.RuleId, f.Location.StartLine ?? 0)));
        Assert.All(result.Findings, f => Assert.Equal(("App/Orders.cs", FindingKind.Sast, Severity.Low), (f.Location.FilePath, f.Kind, f.Severity)));
        Assert.Equal("'Orders.Read()' is obsolete: 'Use Load.'", result.Findings[0].Message);
        Assert.DoesNotContain(")", result.Findings[0].HelpUri!.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Errors_and_warnings_treated_as_errors_are_medium()
    {
        await WriteProjectAsync("App", "<WarningsAsErrors>CS0618</WarningsAsErrors>");
        Write("App/Orders.cs", Problems);
        Write("App/Broken.cs", "class Broken { int Size() => \"x\"; }");

        var result = await ScanAsync();

        Assert.Equal(
            [("compiler/CS0029", Severity.Medium), ("compiler/CS0618", Severity.Medium), ("compiler/CS8600", Severity.Low)],
            result.Findings.Select(f => (f.RuleId, f.Severity)));
    }

    [Fact]
    public async Task What_the_project_and_the_code_silence_is_not_reported()
    {
        await WriteProjectAsync("App", "<NoWarn>$(NoWarn);CS0618</NoWarn>");
        Write("App/Orders.cs", Problems.Replace("string name = null;", "string name = null; // lydius:allow tested as empty", StringComparison.Ordinal));
        Write("App/Pragma.cs", "#pragma warning disable CS0162\nclass Pragma { int A() { return 1; return 2; } }");
        Write("App/Config.cs", "class Config { int A() { return 1; return 2; } }");
        Write(".editorconfig", "root = true\n[Config.cs]\ndotnet_diagnostic.CS0162.severity = none\n");

        var result = await ScanAsync();

        Assert.Empty(result.Findings);
        Assert.Equal(1, result.Allowed);
    }

    [Fact]
    public async Task A_problem_one_of_lydius_rules_reports_too_is_one_issue()
    {
        await WriteProjectAsync("App");
        Write("App/Twice.cs", """
            using System.Threading.Tasks;

            namespace App;

            public class Base
            {
                public void Go() { }
            }

            public class Twice : Base
            {
                private int written = 2;
                private int untouched;
                private string? never;

                private void Go() { }

                public string? Never() => never;

                public async Task RunAsync(string? text)
                {
                    int unused;
                    int assigned = 1;
                    System.Console.WriteLine(text.Length);
                    Task.Delay(1);
                    await Task.Yield();
                }

                public void Self(int x) { x = x; }
            }

            public class Same
            {
                public override bool Equals(object? obj) => obj is Same;
            }
            """);

        var withRules = await ScanAsync(TestRules.All);
        var withoutRules = await ScanAsync();

        Assert.Equal(
            ["CS0108", "CS0168", "CS0169", "CS0219", "CS0414", "CS0649", "CS0659", "CS1717", "CS4014", "CS8602"],
            withoutRules.Findings.Select(f => f.RuleId["compiler/".Length..]).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal([], withRules.Findings.Where(f => f.RuleId.StartsWith("compiler/", StringComparison.Ordinal)).Select(f => f.RuleId));
    }

    [Fact]
    public async Task Moving_the_code_keeps_the_fingerprint()
    {
        await WriteProjectAsync("App");
        Write("App/Orders.cs", Problems);
        var before = await ScanAsync();

        Write("App/Orders.cs", "// A new first line.\n" + Problems);
        var after = await ScanAsync();

        Assert.Equal(before.Findings.Select(f => f.Fingerprint), after.Findings.Select(f => f.Fingerprint));
        Assert.NotEqual(before.Findings[0].Location.StartLine, after.Findings[0].Location.StartLine);
    }

    [Fact]
    public async Task Can_be_turned_off()
    {
        await WriteProjectAsync("App");
        Write("App/Orders.cs", Problems);

        var result = await new CSharpAnalyzer([], compilerDiagnostics: false)
            .ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        Assert.Empty(result.Findings);
    }

    [Fact]
    public async Task Code_without_everything_its_build_has_is_not_judged()
    {
        const string Unresolved = "class Uses { Missing.Type? field; }";
        // Not restored, a generator that cannot be loaded, a reference to a project that cannot be loaded, and no project.
        await WriteProjectAsync("Unrestored", restore: false);
        Write("Unrestored/Uses.cs", Unresolved);
        await WriteProjectAsync("Generated", items: "<Analyzer Include=\"broken.dll\" />");
        Write("Generated/broken.dll", "not an assembly");
        Write("Generated/Uses.cs", Unresolved);
        await WriteProjectAsync("Referencing");
        Write("Referencing/Uses.cs", Unresolved);
        Write("Referencing/Referencing.csproj", ProjectFile("", "<ProjectReference Include=\"../Gone/Gone.csproj\" />"));
        Write("Gone/Gone.csproj", "<Project><this is not xml");
        Write("loose/Uses.cs", Unresolved);

        var result = await ScanAsync();

        Assert.Empty(result.Findings);
        Assert.Contains(result.Problems, p => p.Contains("Unrestored.csproj is not restored", StringComparison.Ordinal));
        Assert.Contains(result.Problems, p => p.StartsWith("Generated: the source generators in broken.dll could not be loaded", StringComparison.Ordinal));
        Assert.Contains(result.Problems, p => p.StartsWith("Referencing: a project it references could not be loaded", StringComparison.Ordinal));
    }

    private Task<CSharpResult> ScanAsync(IReadOnlyList<ICSharpRule>? rules = null) =>
        new CSharpAnalyzer(rules ?? []).ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

    private static string ProjectFile(string properties, string items) => $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <Nullable>enable</Nullable>
            {properties}
          </PropertyGroup>
          <ItemGroup>{items}</ItemGroup>
        </Project>
        """;

    private async Task WriteProjectAsync(string name, string properties = "", string items = "", bool restore = true)
    {
        Write($"{name}/{name}.csproj", ProjectFile(properties, items));
        if (!restore)
        {
            return;
        }

        using var process = Process.Start(new ProcessStartInfo("dotnet", ["restore", $"{name}/{name}.csproj"])
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
        })!;
        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0, output);
    }

    private void Write(string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
