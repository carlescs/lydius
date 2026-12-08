using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads NuGet's <c>obj/project.assets.json</c>, written by <c>dotnet restore</c> for every SDK-style project.
/// Used for projects without a <c>packages.lock.json</c> (most of them), so NuGet dependencies show up as
/// long as the scan runs after a restore. Packages are listed per target (framework, or framework and
/// runtime) under <c>"targets"</c> as <c>"Name/Version"</c>; the project's own references, which make a
/// package direct, are under <c>"project.frameworks"</c>. As for lockfiles, targets are merged, and the graph
/// is built per framework with project references as roots next to direct packages.
/// </summary>
public static class NuGetAssetsFileParser
{
    public const string FileName = "project.assets.json";

    public static ParsedLockfile Read(string json, string manifestPath)
    {
        using var document = Parse(json, manifestPath);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("targets", out var targets) || targets.ValueKind != JsonValueKind.Object)
        {
            throw new LockfileFormatException($"{manifestPath}: {FileName} has no \"targets\" object.");
        }

        var direct = DirectReferences(root);
        var graph = new DependencyGraph();
        var packages = new Dictionary<(string Name, string Version), bool>(NameVersionComparer.Instance);

        // Framework-wide targets ("net8.0") before runtime-specific ones ("net8.0/linux-x64").
        var sections = targets.EnumerateObject()
            .Where(t => t.Value.ValueKind == JsonValueKind.Object)
            .OrderBy(t => t.Name.Contains('/', StringComparison.Ordinal))
            .ToList();

        // Framework -> package name (case-insensitive) -> node.
        var frameworks = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in sections)
        {
            var map = NodesOf(frameworks, section.Name);
            var directHere = DirectFor(direct, section.Name);
            foreach (var entry in section.Value.EnumerateObject())
            {
                AddNode(entry, directHere, map, graph, packages);
            }
        }

        foreach (var section in sections)
        {
            var map = NodesOf(frameworks, section.Name);
            foreach (var entry in section.Value.EnumerateObject())
            {
                AddEdges(entry, map, graph);
            }
        }

        IReadOnlyList<Dependency> dependencies = [.. packages
            .Select(p => new Dependency(Ecosystem.NuGet, p.Key.Name, p.Key.Version, p.Value, manifestPath))
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.Version, StringComparer.Ordinal)];
        return new ParsedLockfile(graph.Link(dependencies), graph);
    }

    private static JsonDocument Parse(string json, string manifestPath)
    {
        try
        {
            return JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            throw new LockfileFormatException($"{manifestPath}: {FileName} is not valid JSON.", ex);
        }
    }

    private static Dictionary<string, int> NodesOf(Dictionary<string, Dictionary<string, int>> frameworks, string target)
    {
        var framework = FrameworkOf(target);
        if (!frameworks.TryGetValue(framework, out var map))
        {
            frameworks[framework] = map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        return map;
    }

    /// <summary>
    /// Adds the node of a target's <c>"Name/Version"</c> entry (a package, or a project reference, which is a root) to
    /// its framework's <paramref name="map"/>, and records a package in <paramref name="packages"/>, direct if any target says so.
    /// </summary>
    private static void AddNode(
        JsonProperty entry,
        HashSet<string> directHere,
        Dictionary<string, int> map,
        DependencyGraph graph,
        Dictionary<(string Name, string Version), bool> packages)
    {
        if (entry.Value.ValueKind != JsonValueKind.Object || !TrySplit(entry.Name, out var name, out var version))
        {
            return;
        }

        var type = entry.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
        var isProject = string.Equals(type, "project", StringComparison.OrdinalIgnoreCase);
        if (!isProject && !string.Equals(type, "package", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var isDirect = !isProject && directHere.Contains(name);
        if (!isProject)
        {
            var key = (name, version);
            packages[key] = isDirect || (packages.TryGetValue(key, out var existing) && existing);
        }

        if (!map.ContainsKey(name))
        {
            map[name] = graph.AddNode(Ecosystem.NuGet, name, isProject ? null : version, isProject || isDirect);
        }
    }

    /// <summary>Links the entry's node to the nodes of its <c>dependencies</c> in the same framework.</summary>
    private static void AddEdges(JsonProperty entry, Dictionary<string, int> map, DependencyGraph graph)
    {
        if (entry.Value.ValueKind != JsonValueKind.Object
            || !TrySplit(entry.Name, out var name, out _)
            || !map.TryGetValue(name, out var parent)
            || !entry.Value.TryGetProperty("dependencies", out var deps) || deps.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var dep in deps.EnumerateObject())
        {
            if (map.TryGetValue(dep.Name, out var child))
            {
                graph.AddEdge(parent, child);
            }
        }
    }

    /// <summary>
    /// Package references of the project itself, by framework alias (<c>project.frameworks.*.dependencies</c>
    /// with target <c>Package</c>). Lock file version 3 keys targets by framework name (".NETCoreApp,Version=v8.0")
    /// and frameworks by alias ("net8.0"), so they are also kept under the framework name when it is given.
    /// </summary>
    private static Dictionary<string, HashSet<string>> DirectReferences(JsonElement root)
    {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        if (!root.TryGetProperty("project", out var project) || project.ValueKind != JsonValueKind.Object
            || !project.TryGetProperty("frameworks", out var frameworks) || frameworks.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var framework in frameworks.EnumerateObject())
        {
            var names = PackageReferences(framework.Value);
            result[framework.Name] = names;
            if (framework.Value.ValueKind == JsonValueKind.Object
                && framework.Value.TryGetProperty("framework", out var full) && full.GetString() is { Length: > 0 } fullName)
            {
                result.TryAdd(fullName, names);
            }
        }

        return result;
    }

    /// <summary>The package references of one of <c>project.frameworks</c>.</summary>
    private static HashSet<string> PackageReferences(JsonElement framework)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (framework.ValueKind != JsonValueKind.Object
            || !framework.TryGetProperty("dependencies", out var deps) || deps.ValueKind != JsonValueKind.Object)
        {
            return names;
        }

        foreach (var dep in deps.EnumerateObject())
        {
            var target = dep.Value.ValueKind == JsonValueKind.Object && dep.Value.TryGetProperty("target", out var t) ? t.GetString() : null;
            if (target is null || string.Equals(target, "Package", StringComparison.OrdinalIgnoreCase))
            {
                names.Add(dep.Name);
            }
        }

        return names;
    }

    /// <summary>Direct references for a target; all frameworks' together when it matches none of them.</summary>
    private static HashSet<string> DirectFor(Dictionary<string, HashSet<string>> direct, string target) =>
        direct.TryGetValue(FrameworkOf(target), out var names)
            ? names
            : direct.Values.SelectMany(n => n).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string FrameworkOf(string target) => target.Split('/')[0];

    /// <summary>Splits <c>"Name/Version"</c>.</summary>
    private static bool TrySplit(string key, out string name, out string version)
    {
        var slash = key.LastIndexOf('/');
        name = slash > 0 ? key[..slash] : string.Empty;
        version = slash > 0 ? key[(slash + 1)..] : string.Empty;
        return name.Length > 0 && version.Length > 0;
    }

    private sealed class NameVersionComparer : IEqualityComparer<(string Name, string Version)>
    {
        public static readonly NameVersionComparer Instance = new();

        public bool Equals((string Name, string Version) x, (string Name, string Version) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Name, y.Name) && StringComparer.OrdinalIgnoreCase.Equals(x.Version, y.Version);

        public int GetHashCode((string Name, string Version) obj) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Version));
    }
}
