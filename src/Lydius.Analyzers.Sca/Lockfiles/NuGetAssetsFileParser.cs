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
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            throw new LockfileFormatException($"{manifestPath}: {FileName} is not valid JSON.", ex);
        }

        using (document)
        {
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
            Dictionary<string, int> NodesOf(string target)
            {
                var framework = FrameworkOf(target);
                if (!frameworks.TryGetValue(framework, out var map))
                {
                    frameworks[framework] = map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                }

                return map;
            }

            foreach (var section in sections)
            {
                var map = NodesOf(section.Name);
                var directHere = DirectFor(direct, section.Name);
                foreach (var entry in section.Value.EnumerateObject())
                {
                    if (entry.Value.ValueKind != JsonValueKind.Object || !TrySplit(entry.Name, out var name, out var version))
                    {
                        continue;
                    }

                    var type = entry.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
                    var isProject = string.Equals(type, "project", StringComparison.OrdinalIgnoreCase);
                    if (!isProject && !string.Equals(type, "package", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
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
            }

            foreach (var section in sections)
            {
                var map = NodesOf(section.Name);
                foreach (var entry in section.Value.EnumerateObject())
                {
                    if (entry.Value.ValueKind == JsonValueKind.Object
                        && TrySplit(entry.Name, out var name, out _)
                        && map.TryGetValue(name, out var parent)
                        && entry.Value.TryGetProperty("dependencies", out var deps) && deps.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var dep in deps.EnumerateObject())
                        {
                            if (map.TryGetValue(dep.Name, out var child))
                            {
                                graph.AddEdge(parent, child);
                            }
                        }
                    }
                }
            }

            IReadOnlyList<Dependency> dependencies = [.. packages
                .Select(p => new Dependency(Ecosystem.NuGet, p.Key.Name, p.Key.Version, p.Value, manifestPath))
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(d => d.Version, StringComparer.Ordinal)];
            return new ParsedLockfile(graph.Link(dependencies), graph);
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
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (framework.Value.ValueKind == JsonValueKind.Object
                && framework.Value.TryGetProperty("dependencies", out var deps) && deps.ValueKind == JsonValueKind.Object)
            {
                foreach (var dep in deps.EnumerateObject())
                {
                    var target = dep.Value.ValueKind == JsonValueKind.Object && dep.Value.TryGetProperty("target", out var t) ? t.GetString() : null;
                    if (target is null || string.Equals(target, "Package", StringComparison.OrdinalIgnoreCase))
                    {
                        names.Add(dep.Name);
                    }
                }
            }

            result[framework.Name] = names;
            if (framework.Value.ValueKind == JsonValueKind.Object
                && framework.Value.TryGetProperty("framework", out var full) && full.GetString() is { Length: > 0 } fullName)
            {
                result.TryAdd(fullName, names);
            }
        }

        return result;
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
