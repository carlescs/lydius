using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lydius.Plugins.Tests;

/// <summary>A rule interface standing in for a host's (<c>ICSharpRule</c>, <c>ISecretRule</c>).</summary>
public interface ITestRule
{
    string Describe();
}

/// <summary>Builds plugin folders with assemblies compiled from source, so each test gets the plugin it needs.</summary>
internal sealed class TestPlugins : IDisposable
{
    private static readonly MetadataReference[] References =
    [
        .. ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => MetadataReference.CreateFromFile(p)),
    ];

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "lydius-plugins-" + Guid.NewGuid().ToString("N"));

    public TestPlugins() => Directory.CreateDirectory(Root);

    /// <summary>Compiles <paramref name="source"/> into <c>&lt;Root&gt;/&lt;folder&gt;/&lt;assemblyName&gt;.dll</c>.</summary>
    public string Add(string folder, string assemblyName, string source)
    {
        var directory = Path.Combine(Root, folder);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, assemblyName + ".dll");
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var result = compilation.Emit(path);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return path;
    }

    /// <summary>A plugin with one rule implementing <see cref="ITestRule"/>.</summary>
    public string AddPlugin(string id, string ruleId = "test/rule", int apiVersion = LydiusPluginAttribute.CurrentApiVersion, [CallerMemberName] string? name = null) =>
        Add(id, "Plugin_" + id.Replace('.', '_'), $$"""
            using Lydius.Core.Findings;
            using Lydius.Plugins;
            using Lydius.Plugins.Tests;

            [assembly: LydiusPlugin("{{id}}", "Test plugin", "For {{name}}.", ApiVersion = {{apiVersion}})]
            [assembly: System.Reflection.AssemblyInformationalVersion("1.2.3")]

            [LydiusRule("{{ruleId}}", FindingKind.Sast, "Test rule", Severity.High, "Finds tests.", HelpUri = "https://example.com/rule", Group = " Testing ")]
            [RuleParameter("limit", RuleParameterType.Integer, "Limit", "How many.", Default = 3, Minimum = 1, Maximum = 10)]
            public sealed class TestRule(RuleParameters parameters) : ITestRule
            {
                public string Describe() => "limit " + parameters.GetInt32("limit", -1);
            }

            public sealed class NotARule : ITestRule
            {
                public string Describe() => "not a rule";
            }
            """);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (UnauthorizedAccessException)
        {
            // A loaded assembly can still be mapped on some systems; the temp folder is cleaned up later.
        }
        catch (IOException)
        {
            // Another process (an indexer, an antivirus) may hold a file open; the temp folder is cleaned up later.
        }
    }
}
