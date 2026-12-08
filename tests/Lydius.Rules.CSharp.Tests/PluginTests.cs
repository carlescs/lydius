using Lydius.Core.Findings;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests
{
    /// <summary>Rule ids are part of every fingerprint: renaming or dropping one reopens every issue it found.</summary>
    private static readonly string[] KnownIds =
    [
        "csharp/async-void", "csharp/binary-formatter", "csharp/code-injection", "csharp/command-injection",
        "csharp/csrf-disabled", "csharp/cyclomatic-complexity", "csharp/hardcoded-credential", "csharp/input-validation-disabled",
        "csharp/insecure-random", "csharp/insecure-temp-file", "csharp/jwt-validation-disabled", "csharp/nested-ternary",
        "csharp/null-dereference", "csharp/path-traversal", "csharp/permissive-cors", "csharp/regex-dos",
        "csharp/request-size-limit-disabled", "csharp/sensitive-data-exposure", "csharp/sql-injection", "csharp/ssrf",
        "csharp/sync-over-async", "csharp/tls-validation-disabled", "csharp/unbounded-stackalloc", "csharp/undisposed-field",
        "csharp/undisposed-local", "csharp/unobserved-task", "csharp/unrestricted-file-upload", "csharp/weak-cipher",
        "csharp/weak-hash", "csharp/xss", "csharp/xxe",
    ];

    [Fact]
    public void The_assembly_is_a_plugin()
    {
        var plugin = RuleMetadata.ReadPlugin(typeof(WeakHashRule).Assembly);

        Assert.NotNull(plugin);
        Assert.Equal("lydius.csharp", plugin.Id);
        Assert.Equal(LydiusPluginAttribute.CurrentApiVersion, plugin.ApiVersion);
        Assert.False(string.IsNullOrWhiteSpace(plugin.Description));
    }

    [Fact]
    public void Rule_ids_never_change()
    {
        Assert.Equal(KnownIds, TestRules.All.Select(r => r.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_rule_is_described()
    {
        Assert.All(TestRules.All.Select(RuleMetadata.Of), rule =>
        {
            Assert.Equal(FindingKind.Sast, rule.Kind);
            Assert.Equal("lydius.csharp", rule.PluginId);
            Assert.False(string.IsNullOrWhiteSpace(rule.Name));
            Assert.False(string.IsNullOrWhiteSpace(rule.Description));
            Assert.NotNull(rule.Severity);
            Assert.NotNull(rule.HelpUri);
        });
    }

    [Fact]
    public void The_complexity_maximum_is_a_parameter()
    {
        var parameter = Assert.Single(RuleMetadata.Of(typeof(CyclomaticComplexityRule)).Parameters);

        Assert.Equal((CyclomaticComplexityRule.MaximumParameter, RuleParameterType.Integer, 1d, 1000d), (parameter.Name, parameter.Type, parameter.Minimum, parameter.Maximum));
        Assert.Equal(CyclomaticComplexityRule.DefaultMaximum, parameter.Default!.Value.GetInt32());
    }

    [Fact]
    public void Read_without_loading_it_the_plugin_lists_the_same_rules()
    {
        var folder = Path.Combine(Path.GetTempPath(), "lydius-plugins-" + Guid.NewGuid().ToString("N"));
        var pluginFolder = Path.Combine(folder, "Lydius.Rules.CSharp");
        Directory.CreateDirectory(pluginFolder);
        try
        {
            var assembly = typeof(WeakHashRule).Assembly.Location;
            File.Copy(assembly, Path.Combine(pluginFolder, Path.GetFileName(assembly)));

            var catalog = PluginCatalog.Read(folder);

            Assert.Empty(catalog.Problems);
            var plugin = Assert.Single(catalog.Plugins);
            Assert.Equal(
                TestRules.All.Select(RuleMetadata.Of).OrderBy(r => r.Id, StringComparer.Ordinal).Select(Describe),
                plugin.Rules.OrderBy(r => r.Id, StringComparer.Ordinal).Select(Describe));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Describe(RuleDefinition rule) =>
        $"{rule.Id}|{rule.Kind}|{rule.Name}|{rule.Severity}|{rule.HelpUri}|{rule.PluginId}|"
        + string.Join(";", rule.Parameters.Select(p => $"{p.Name}:{p.Type}:{p.Default}:{p.Minimum}:{p.Maximum}"));
}
