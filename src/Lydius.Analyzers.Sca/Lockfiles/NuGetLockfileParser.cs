using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads NuGet <c>packages.lock.json</c> (lock file versions 1 and 2). Packages are listed per target
/// framework (and runtime); they are merged, and a package is direct if any target references it directly.
/// The dependency graph is built per target framework (runtime-specific sections join their framework's),
/// with project references as roots next to direct packages.
/// </summary>
public static class NuGetLockfileParser
{
    public const string FileName = "packages.lock.json";

    public static IReadOnlyList<Dependency> Parse(string json, string manifestPath) => Read(json, manifestPath).Dependencies;

    public static ParsedLockfile Read(string json, string manifestPath)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            throw new LockfileFormatException($"{manifestPath} is not valid JSON.", ex);
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty("dependencies", out var targets) || targets.ValueKind != JsonValueKind.Object)
            {
                throw new LockfileFormatException($"{manifestPath} has no \"dependencies\" object.");
            }

            // (name, version) -> isDirect. Name comparison is case-insensitive, as in NuGet.
            var packages = new Dictionary<(string Name, string Version), bool>(NameVersionComparer.Instance);

            foreach (var target in targets.EnumerateObject())
            {
                if (target.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (var package in target.Value.EnumerateObject())
                {
                    var type = package.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
                    var resolved = package.Value.TryGetProperty("resolved", out var r) ? r.GetString() : null;

                    // "Project" entries are project references inside the same repo, not packages.
                    if (string.Equals(type, "Project", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(resolved))
                    {
                        continue;
                    }

                    var key = (package.Name, resolved);
                    var isDirect = string.Equals(type, "Direct", StringComparison.OrdinalIgnoreCase);
                    packages[key] = isDirect || (packages.TryGetValue(key, out var existing) && existing);
                }
            }

            IReadOnlyList<Dependency> dependencies = [.. packages
                .Select(p => new Dependency(Ecosystem.NuGet, p.Key.Name, p.Key.Version, p.Value, manifestPath))
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(d => d.Version, StringComparer.Ordinal)];
            var graph = BuildGraph(targets);
            return new ParsedLockfile(graph.Link(dependencies), graph);
        }
    }

    private static DependencyGraph BuildGraph(JsonElement targets)
    {
        var graph = new DependencyGraph();

        // Framework-wide sections ("net8.0") before runtime-specific ones ("net8.0/linux-x64"), which
        // mostly repeat their framework's packages and depend on them.
        var sections = targets.EnumerateObject()
            .Where(t => t.Value.ValueKind == JsonValueKind.Object)
            .OrderBy(t => t.Name.Contains('/', StringComparison.Ordinal))
            .ToList();

        // Framework -> package name (case-insensitive) -> node.
        var frameworks = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> NodesOf(JsonProperty section)
        {
            var framework = section.Name.Split('/')[0];
            if (!frameworks.TryGetValue(framework, out var map))
            {
                frameworks[framework] = map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }

            return map;
        }

        foreach (var section in sections)
        {
            var map = NodesOf(section);
            foreach (var package in section.Value.EnumerateObject())
            {
                if (map.ContainsKey(package.Name) || package.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var type = package.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
                var isProject = string.Equals(type, "Project", StringComparison.OrdinalIgnoreCase);
                var resolved = package.Value.TryGetProperty("resolved", out var r) ? r.GetString() : null;
                if (!isProject && string.IsNullOrWhiteSpace(resolved))
                {
                    continue;
                }

                var isRoot = isProject || string.Equals(type, "Direct", StringComparison.OrdinalIgnoreCase);
                map[package.Name] = graph.AddNode(Ecosystem.NuGet, package.Name, isProject ? null : resolved, isRoot);
            }
        }

        foreach (var section in sections)
        {
            var map = NodesOf(section);
            foreach (var package in section.Value.EnumerateObject())
            {
                if (package.Value.ValueKind == JsonValueKind.Object
                    && map.TryGetValue(package.Name, out var parent)
                    && package.Value.TryGetProperty("dependencies", out var deps) && deps.ValueKind == JsonValueKind.Object)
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

        return graph;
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
