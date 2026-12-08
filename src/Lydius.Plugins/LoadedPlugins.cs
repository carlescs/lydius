using System.Reflection;
using System.Runtime.Loader;

namespace Lydius.Plugins;

/// <summary>
/// Plugins loaded to run their rules, each in its own collectible <see cref="AssemblyLoadContext"/>. Dispose unloads them;
/// the runtime frees them once nothing refers to their rules any more.
/// </summary>
public sealed class LoadedPlugins : IDisposable
{
    private readonly List<(PluginInfo Info, PluginLoadContext Context, Assembly Assembly)> plugins;

    private LoadedPlugins(List<(PluginInfo, PluginLoadContext, Assembly)> plugins) => this.plugins = plugins;

    public IReadOnlyList<PluginInfo> Plugins => [.. plugins.Select(p => p.Info)];

    /// <summary>Loads the plugins of a catalog, skipping those <paramref name="include"/> rejects (for example, all of whose rules are off).</summary>
    public static LoadedPlugins Load(PluginCatalog catalog, Func<PluginInfo, bool>? include = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var loaded = new List<(PluginInfo, PluginLoadContext, Assembly)>();
        foreach (var plugin in catalog.Plugins.Where(p => include?.Invoke(p) ?? true))
        {
            var context = new PluginLoadContext(plugin.AssemblyPath);
            loaded.Add((plugin, context, context.LoadFromAssemblyPath(plugin.AssemblyPath)));
        }

        return new LoadedPlugins(loaded);
    }

    /// <summary>Creates every rule of type <typeparamref name="T"/> in the loaded plugins (see <see cref="RuleFactory.Create{T}"/>).</summary>
    public IReadOnlyList<T> CreateRules<T>(Func<RuleDefinition, RuleParameters>? parameters = null, Func<RuleDefinition, bool>? include = null)
        where T : class =>
        [.. plugins.SelectMany(p => RuleFactory.Create<T>(p.Assembly, parameters, include))];

    public void Dispose()
    {
        foreach (var (_, context, _) in plugins)
        {
            context.Unload();
        }

        plugins.Clear();
    }

    /// <summary>
    /// Loads one plugin. Assemblies the host ships (the plugin contract, analyzers, Roslyn, the runtime) come from the host,
    /// so a plugin's rules implement the host's interfaces; anything else comes from the plugin's folder.
    /// </summary>
    internal sealed class PluginLoadContext(string assemblyPath) : AssemblyLoadContext($"lydius-plugin:{Path.GetFileNameWithoutExtension(assemblyPath)}", isCollectible: true)
    {
        private static readonly Lazy<HashSet<string>> HostAssemblies = new(() =>
            [.. ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>()]);

        private readonly AssemblyDependencyResolver resolver = new(assemblyPath);

        private readonly string directory = Path.GetDirectoryName(assemblyPath)!;

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name is null || HostAssemblies.Value.Contains(assemblyName.Name))
            {
                return null;
            }

            var path = resolver.ResolveAssemblyToPath(assemblyName);
            if (path is null)
            {
                var local = Path.Combine(directory, assemblyName.Name + ".dll");
                path = File.Exists(local) ? local : null;
            }

            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName) =>
            resolver.ResolveUnmanagedDllToPath(unmanagedDllName) is { } path ? LoadUnmanagedDllFromPath(path) : IntPtr.Zero;
    }
}
