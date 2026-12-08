using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Lydius.Plugins.Tests;

public sealed class LoadedPluginsTests
{
    [Fact]
    public void Creates_rules_with_the_project_parameters()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.one");
        var catalog = PluginCatalog.Read(plugins.Root);

        using var loaded = LoadedPlugins.Load(catalog);
        var withDefaults = Assert.Single(loaded.CreateRules<ITestRule>());
        var configured = Assert.Single(loaded.CreateRules<ITestRule>(
            rule => new RuleParameters(rule.Parameters, new Dictionary<string, JsonElement> { ["limit"] = JsonSerializer.SerializeToElement(7) })));

        Assert.Equal("limit 3", withDefaults.Describe());
        Assert.Equal("limit 7", configured.Describe());
    }

    [Fact]
    public void Rules_can_be_left_out()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.one");

        using var loaded = LoadedPlugins.Load(PluginCatalog.Read(plugins.Root));

        Assert.Empty(loaded.CreateRules<ITestRule>(include: rule => rule.Id != "test/rule"));
    }

    [Fact]
    public void Disposing_unloads_the_plugins()
    {
        using var plugins = new TestPlugins();
        plugins.AddPlugin("test.one");

        var context = LoadAndRun(PluginCatalog.Read(plugins.Root));
        for (var i = 0; context.IsAlive && i < 20; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(context.IsAlive);
    }

    /// <summary>Loads, runs and disposes the plugin in a frame of its own, so no local keeps it alive.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadAndRun(PluginCatalog catalog)
    {
        using var loaded = LoadedPlugins.Load(catalog);
        var rule = Assert.Single(loaded.CreateRules<ITestRule>());
        Assert.Equal("limit 3", rule.Describe());
        var context = System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(rule.GetType().Assembly)!;
        Assert.True(context.IsCollectible);
        return new WeakReference(context);
    }
}
