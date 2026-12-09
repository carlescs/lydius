using System.Reflection;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Testing;

/// <summary>
/// What every first-party rule plugin promises (ADR 0040): it describes itself, so hosts list and configure its rules
/// from its attributes alone, and its rule ids never change. Each plugin's test project derives from this.
/// </summary>
public abstract class PluginContractTests
{
    /// <summary>The plugin's id, as its <see cref="LydiusPluginAttribute"/> gives it.</summary>
    protected abstract string PluginId { get; }

    protected abstract Assembly PluginAssembly { get; }

    /// <summary>Rule ids are part of every fingerprint: renaming or dropping one reopens every issue it found.</summary>
    protected abstract IReadOnlyList<string> KnownIds { get; }

    /// <summary>The plugin's rules, created as a host would.</summary>
    protected abstract IEnumerable<object> CreatedRules { get; }

    private IEnumerable<RuleDefinition> Rules => CreatedRules.Select(r => RuleMetadata.Of(r.GetType()));

    [Fact]
    public void The_assembly_is_a_plugin()
    {
        var plugin = RuleMetadata.ReadPlugin(PluginAssembly);

        Assert.NotNull(plugin);
        Assert.Equal(PluginId, plugin.Id);
        Assert.Equal(LydiusPluginAttribute.CurrentApiVersion, plugin.ApiVersion);
        Assert.False(string.IsNullOrWhiteSpace(plugin.Description));
    }

    [Fact]
    public void Rule_ids_never_change() => Assert.Equal(KnownIds, Rules.Select(r => r.Id).Order(StringComparer.Ordinal));

    [Fact]
    public void Every_rule_is_described()
    {
        Assert.All(Rules, rule =>
        {
            Assert.Equal(FindingKind.Sast, rule.Kind);
            Assert.Equal(PluginId, rule.PluginId);
            Assert.False(string.IsNullOrWhiteSpace(rule.Name));
            Assert.False(string.IsNullOrWhiteSpace(rule.Description));
            Assert.NotNull(rule.Severity);
            Assert.NotNull(rule.HelpUri);
            Assert.False(string.IsNullOrWhiteSpace(rule.Group));
        });
    }

    [Fact]
    public void Read_without_loading_it_the_plugin_lists_the_same_rules()
    {
        var folder = Path.Combine(Path.GetTempPath(), "lydius-plugins-" + Guid.NewGuid().ToString("N"));
        var assembly = PluginAssembly.Location;
        var pluginFolder = Path.Combine(folder, Path.GetFileNameWithoutExtension(assembly));
        Directory.CreateDirectory(pluginFolder);
        try
        {
            File.Copy(assembly, Path.Combine(pluginFolder, Path.GetFileName(assembly)));

            var catalog = PluginCatalog.Read(folder);

            Assert.Empty(catalog.Problems);
            var plugin = Assert.Single(catalog.Plugins);
            Assert.Equal(
                Rules.OrderBy(r => r.Id, StringComparer.Ordinal).Select(Describe),
                plugin.Rules.OrderBy(r => r.Id, StringComparer.Ordinal).Select(Describe));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Describe(RuleDefinition rule) =>
        $"{rule.Id}|{rule.Kind}|{rule.Name}|{rule.Severity}|{rule.HelpUri}|{rule.PluginId}|{rule.Group}|"
        + string.Join(
            ";",
            rule.Parameters.Select(p =>
                $"{p.Name}:{p.Type}:{p.Default}:{p.Minimum}:{p.Maximum}:{string.Join(",", p.Options ?? [])}"));
}
