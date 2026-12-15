using Lydius.Core.Findings;

namespace Lydius.Plugins.Tests;

public sealed class PluginCatalogTests
{
    [Fact]
    public void A_missing_folder_has_no_plugins() =>
        Assert.Same(PluginCatalog.Empty, PluginCatalog.Read(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

    [Fact]
    public void Reads_plugins_and_their_rules_from_attributes()
    {
        using var plugins = new TestPlugins();
        var path = plugins.AddPlugin("test.one");

        var catalog = PluginCatalog.Read(plugins.Root);

        Assert.Empty(catalog.Problems);
        var plugin = Assert.Single(catalog.Plugins);
        Assert.Equal(("test.one", "Test plugin", "1.2.3", path), (plugin.Id, plugin.Name, plugin.Version, plugin.AssemblyPath));
        var rule = Assert.Single(plugin.Rules);
        Assert.Equal(
            ("test/rule", FindingKind.Sast, "Test rule", "Finds tests.", (Severity?)Severity.High, "https://example.com/rule", "test.one", "Testing"),
            (rule.Id, rule.Kind, rule.Name, rule.Description, rule.Severity, rule.HelpUri?.AbsoluteUri, rule.PluginId, rule.Group));
        var parameter = Assert.Single(rule.Parameters);
        Assert.Equal(("limit", RuleParameterType.Integer, 3, 1d, 10d), (parameter.Name, parameter.Type, parameter.Default!.Value.GetInt32(), parameter.Minimum, parameter.Maximum));
    }

    [Fact]
    public void Rules_without_a_group_have_none()
    {
        using var plugins = new TestPlugins();
        plugins.Add("test.groups", "Plugin_test_groups", """
            using Lydius.Core.Findings;
            using Lydius.Plugins;

            [assembly: LydiusPlugin("test.groups", "Groups", "For groups.")]

            [LydiusRule("test/none", FindingKind.Sast, "No group", Severity.Low, "Finds nothing.")]
            public sealed class NoGroupRule;

            [LydiusRule("test/blank", FindingKind.Sast, "Blank group", Severity.Low, "Finds nothing.", Group = "  ")]
            public sealed class BlankGroupRule;
            """);

        var plugin = Assert.Single(PluginCatalog.Read(plugins.Root).Plugins);

        Assert.All(plugin.Rules, rule => Assert.Null(rule.Group));
    }

    [Fact]
    public void Rules_are_on_by_default_unless_they_say_otherwise()
    {
        using var plugins = new TestPlugins();
        plugins.Add("test.defaults", "Plugin_test_defaults", """
            using Lydius.Core.Findings;
            using Lydius.Plugins;

            [assembly: LydiusPlugin("test.defaults", "Defaults", "For defaults.")]

            [LydiusRule("test/on", FindingKind.Sast, "On", Severity.Low, "Finds nothing.")]
            public sealed class OnRule;

            [LydiusRule("test/on-explicitly", FindingKind.Sast, "On explicitly", Severity.Low, "Finds nothing.", EnabledByDefault = true)]
            public sealed class OnExplicitlyRule;

            [LydiusRule("test/off", FindingKind.Sast, "Off", Severity.Low, "Finds nothing.", EnabledByDefault = false)]
            public sealed class OffRule;
            """);

        var plugin = Assert.Single(PluginCatalog.Read(plugins.Root).Plugins);

        Assert.Equal(
            [("test/off", false), ("test/on", true), ("test/on-explicitly", true)],
            plugin.Rules.Select(r => (r.Id, r.EnabledByDefault)).OrderBy(r => r.Id, StringComparer.Ordinal));
    }

    [Fact]
    public void Assemblies_without_the_plugin_attribute_are_dependencies()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.one");
        plugins.Add("test.one", "Helper", "public static class Helper { }");

        var catalog = PluginCatalog.Read(plugins.Root);

        Assert.Empty(catalog.Problems);
        Assert.Single(catalog.Plugins);
    }

    [Fact]
    public void Plugins_for_another_api_version_are_left_out()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.future", apiVersion: LydiusPluginAttribute.CurrentApiVersion + 1);

        var catalog = PluginCatalog.Read(plugins.Root);

        Assert.Empty(catalog.Plugins);
        Assert.Contains("plugin API", Assert.Single(catalog.Problems).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_rule_id_may_belong_to_one_plugin_only()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.a");
        plugins.AddPlugin("test.b");
        plugins.AddPlugin("test.c", ruleId: Core.Rules.RuleCatalog.VulnerableDependencyId);

        var catalog = PluginCatalog.Read(plugins.Root);

        Assert.Equal(["test.a"], catalog.Plugins.Select(p => p.Id));
        Assert.Equal(2, catalog.Problems.Count);
    }

    [Fact]
    public void Files_that_are_not_assemblies_are_reported()
    {
        using var plugins = new TestPlugins();
        Directory.CreateDirectory(Path.Combine(plugins.Root, "broken"));
        File.WriteAllText(Path.Combine(plugins.Root, "broken", "Broken.dll"), "not an assembly");

        var catalog = PluginCatalog.Read(plugins.Root);

        Assert.Empty(catalog.Plugins);
        Assert.Single(catalog.Problems);
    }

    [Fact]
    public void The_registry_adds_the_built_in_advisory_rule()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.one");

        var registry = new RuleRegistry(PluginCatalog.Read(plugins.Root));

        Assert.Equal([Core.Rules.RuleCatalog.VulnerableDependencyId, "test/rule"], registry.All.Select(r => r.Id));
        Assert.Equal("https://example.com/rule", registry.DefaultHelpUri(FindingKind.Sast, "test/rule"));
        Assert.Equal("https://osv.dev/vulnerability/GHSA-1", registry.DefaultHelpUri(FindingKind.Sca, "GHSA-1"));
        Assert.Null(registry.DefaultHelpUri(FindingKind.Sast, "test/unknown"));
    }
}
