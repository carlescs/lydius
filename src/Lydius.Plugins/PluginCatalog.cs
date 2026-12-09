using System.Reflection;
using System.Runtime.InteropServices;

namespace Lydius.Plugins;

/// <summary>A plugin found in the plugins folder, with its rules.</summary>
/// <param name="AssemblyPath">The plugin's assembly.</param>
public sealed record PluginInfo(
    string Id,
    string Name,
    string Description,
    string? Version,
    string AssemblyPath,
    IReadOnlyList<RuleDefinition> Rules);

/// <summary>Something wrong with a plugin, which is then left out.</summary>
public sealed record PluginProblem(string Path, string Message);

/// <summary>The plugins of a folder, read without running their code.</summary>
public sealed record PluginCatalog(IReadOnlyList<PluginInfo> Plugins, IReadOnlyList<PluginProblem> Problems)
{
    /// <summary>Environment variable naming the plugins folder, for the CLI and the server.</summary>
    public const string PathVariable = "LYDIUS_PLUGINS";

    public static PluginCatalog Empty { get; } = new([], []);

    /// <summary>The folder hosts use when none is configured: <c>plugins</c> next to the application.</summary>
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "plugins");

    /// <summary>
    /// Reads every plugin in <paramref name="pluginsPath"/>: each subfolder holds one plugin's assemblies and their private
    /// dependencies. Assemblies are inspected with a <see cref="MetadataLoadContext"/>, which runs no code and is unloaded
    /// before this returns. A missing folder is an empty catalog.
    /// </summary>
    public static PluginCatalog Read(string pluginsPath)
    {
        ArgumentNullException.ThrowIfNull(pluginsPath);
        if (!Directory.Exists(pluginsPath))
        {
            return Empty;
        }

        var plugins = new List<PluginInfo>();
        var problems = new List<PluginProblem>();
        var pluginIds = new HashSet<string>(StringComparer.Ordinal);
        var ruleIds = new HashSet<string>(StringComparer.Ordinal) { Core.Rules.RuleCatalog.VulnerableDependencyId };

        foreach (var directory in Directory.GetDirectories(pluginsPath).Order(StringComparer.Ordinal))
        {
            foreach (var plugin in ReadDirectory(directory, problems))
            {
                if (!pluginIds.Add(plugin.Id))
                {
                    problems.Add(new PluginProblem(plugin.AssemblyPath, $"Another plugin already has the id '{plugin.Id}'."));
                    continue;
                }

                var duplicate = plugin.Rules.FirstOrDefault(r => ruleIds.Contains(r.Id));
                if (duplicate is not null)
                {
                    problems.Add(new PluginProblem(plugin.AssemblyPath, $"Another plugin already has the rule '{duplicate.Id}'."));
                    continue;
                }

                ruleIds.UnionWith(plugin.Rules.Select(r => r.Id));
                plugins.Add(plugin);
            }
        }

        return new PluginCatalog(plugins, problems);
    }

    private static List<PluginInfo> ReadDirectory(string directory, List<PluginProblem> problems)
    {
        var found = new List<PluginInfo>();
        var assemblies = Directory.GetFiles(directory, "*.dll").Order(StringComparer.Ordinal).ToList();
        if (assemblies.Count == 0)
        {
            return found;
        }

        using var context = new MetadataLoadContext(new PathAssemblyResolver(ResolverPaths(assemblies)), typeof(object).Assembly.GetName().Name);
        foreach (var path in assemblies)
        {
            try
            {
                var assembly = context.LoadFromAssemblyPath(path);
                if (RuleMetadata.ReadPlugin(assembly) is not { } plugin)
                {
                    continue; // a dependency of the plugin
                }

                if (plugin.ApiVersion != LydiusPluginAttribute.CurrentApiVersion)
                {
                    problems.Add(new PluginProblem(
                        path,
                        $"Plugin '{plugin.Id}' was written for plugin API {plugin.ApiVersion}; this version of Lydius supports {LydiusPluginAttribute.CurrentApiVersion}."));
                    continue;
                }

                var rules = ReadRules(assembly, plugin, path, problems);

                var duplicate = rules.GroupBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
                if (duplicate is not null)
                {
                    problems.Add(new PluginProblem(path, $"Plugin '{plugin.Id}' has more than one rule with the id '{duplicate.Key}'."));
                    continue;
                }

                found.Add(new PluginInfo(plugin.Id, plugin.Name, plugin.Description, plugin.Version, path, rules));
            }
            catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or FileNotFoundException)
            {
                problems.Add(new PluginProblem(path, ex.Message));
            }
        }

        return found;
    }

    /// <summary>The plugin's rules; a type whose attributes cannot be read is reported in <paramref name="problems"/> and left out.</summary>
    private static List<RuleDefinition> ReadRules(Assembly assembly, PluginMetadata plugin, string path, List<PluginProblem> problems)
    {
        var rules = new List<RuleDefinition>();
        foreach (var type in Types(assembly))
        {
            try
            {
                if (RuleMetadata.Read(type, plugin) is { } rule)
                {
                    rules.Add(rule);
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException or FormatException or InvalidCastException or IndexOutOfRangeException)
            {
                problems.Add(new PluginProblem(path, $"{type.FullName}: {ex.Message}"));
            }
        }

        return rules;
    }

    private static IEnumerable<Type> Types(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    /// <summary>The runtime's assemblies, the host's (which provide the plugin contract and shared libraries) and the plugin's own.</summary>
    private static Dictionary<string, string>.ValueCollection ResolverPaths(IEnumerable<string> pluginAssemblies)
    {
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Add(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                byName.TryAdd(Path.GetFileName(path), path);
            }
        }

        Add(pluginAssemblies);
        Add(new[] { typeof(LydiusPluginAttribute).Assembly.Location, typeof(Core.Findings.Severity).Assembly.Location }.Where(p => p.Length > 0));
        Add(Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"));
        Add(Directory.GetFiles(AppContext.BaseDirectory, "*.dll"));
        return byName.Values;
    }
}
