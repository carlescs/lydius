using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads npm <c>package-lock.json</c>. Lockfile versions 2 and 3 use the flat <c>packages</c> map;
/// version 1 uses the nested <c>dependencies</c> tree. Direct dependencies are those declared by the
/// root package (taken from the lockfile's root entry, or the sibling <c>package.json</c> for v1).
/// The dependency graph follows Node's resolution: a package's dependency is the nearest install of that
/// name in a <c>node_modules</c> folder at or above it (v1: in its own or an enclosing <c>dependencies</c>).
/// </summary>
public static class NpmLockfileParser
{
    public const string FileName = "package-lock.json";

    private const string NodeModules = "node_modules/";

    /// <param name="json">Content of package-lock.json.</param>
    /// <param name="manifestPath">Workspace-relative path, used in results and errors.</param>
    /// <param name="packageJson">Content of the sibling package.json, if any. Only needed for lockfile v1.</param>
    public static IReadOnlyList<Dependency> Parse(string json, string manifestPath, string? packageJson = null) =>
        Read(json, manifestPath, packageJson).Dependencies;

    /// <inheritdoc cref="Parse"/>
    public static ParsedLockfile Read(string json, string manifestPath, string? packageJson = null)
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
            var root = document.RootElement;
            var results = new HashSet<Dependency>();
            var graph = new DependencyGraph();

            if (root.TryGetProperty("packages", out var packages) && packages.ValueKind == JsonValueKind.Object)
            {
                ParsePackagesMap(packages, manifestPath, results);
                BuildPackagesGraph(packages, graph);
            }
            else if (root.TryGetProperty("dependencies", out var tree) && tree.ValueKind == JsonValueKind.Object)
            {
                var direct = ReadDeclaredNames(packageJson, manifestPath);
                ParseDependencyTree(tree, manifestPath, direct, isTopLevel: true, results);
                BuildTreeGraph(tree, direct, [], graph);
            }
            else
            {
                throw new LockfileFormatException($"{manifestPath} has neither \"packages\" nor \"dependencies\".");
            }

            return new ParsedLockfile(
                graph.Link([.. results.OrderBy(d => d.Name, StringComparer.Ordinal).ThenBy(d => d.Version, StringComparer.Ordinal)]),
                graph);
        }
    }

    /// <summary>v2/v3: nodes are the installs in <c>packages</c>; workspace members are roots, like the root's own dependencies.</summary>
    private static void BuildPackagesGraph(JsonElement packages, DependencyGraph graph)
    {
        var nodes = new Dictionary<string, int>(StringComparer.Ordinal);
        var links = new Dictionary<string, string>(StringComparer.Ordinal);
        AddNodes(packages, graph, nodes, links);
        AddEdges(packages, graph, nodes, links);
    }

    /// <summary>Adds a node for each install and workspace member, and collects workspace links.</summary>
    private static void AddNodes(JsonElement packages, DependencyGraph graph, Dictionary<string, int> nodes, Dictionary<string, string> links)
    {
        foreach (var entry in packages.EnumerateObject())
        {
            var value = entry.Value;
            if (entry.Name.Length == 0 || value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (value.TryGetProperty("link", out var link) && link.ValueKind == JsonValueKind.True)
            {
                if (value.TryGetProperty("resolved", out var target) && target.GetString() is { } targetPath)
                {
                    links[entry.Name] = targetPath;
                }

                continue;
            }

            AddInstall(entry.Name, value, graph, nodes);
        }
    }

    /// <summary>Links each install to the installs its dependencies resolve to; the root package's dependencies become roots.</summary>
    private static void AddEdges(JsonElement packages, DependencyGraph graph, Dictionary<string, int> nodes, Dictionary<string, string> links)
    {
        foreach (var entry in packages.EnumerateObject())
        {
            var isRootPackage = entry.Name.Length == 0;
            if (entry.Value.ValueKind != JsonValueKind.Object || (!isRootPackage && !nodes.ContainsKey(entry.Name)))
            {
                continue;
            }

            var isLocal = !entry.Name.Contains(NodeModules, StringComparison.Ordinal);
            var children = DependencyNames(entry.Value, includeDev: isLocal)
                .Select(dependency => Resolve(nodes, links, entry.Name, dependency))
                .OfType<int>();
            foreach (var child in children)
            {
                if (isRootPackage)
                {
                    graph.MarkRoot(child);
                }
                else
                {
                    graph.AddEdge(nodes[entry.Name], child);
                }
            }
        }
    }

    /// <summary>Adds the node of the <c>packages</c> entry at <paramref name="path"/>: an install, or a workspace member.</summary>
    private static void AddInstall(string path, JsonElement value, DependencyGraph graph, Dictionary<string, int> nodes)
    {
        var version = NonEmptyString(value, "version");
        var name = NonEmptyString(value, "name");
        var index = path.LastIndexOf(NodeModules, StringComparison.Ordinal);
        if (index < 0)
        {
            // A workspace member: local code, part of the project itself.
            nodes[path] = graph.AddNode(Ecosystem.Npm, name ?? path, version, isRoot: true);
        }
        else if (version is not null)
        {
            nodes[path] = graph.AddNode(Ecosystem.Npm, name ?? path[(index + NodeModules.Length)..], version, isRoot: false);
        }
    }

    private static string? NonEmptyString(JsonElement value, string property) =>
        value.TryGetProperty(property, out var element) && element.GetString() is { Length: > 0 } text ? text : null;

    /// <summary>
    /// The install that <paramref name="name"/> means for the package at <paramref name="from"/>: Node's lookup, in its own
    /// <c>node_modules</c>, then each enclosing one, following workspace links.
    /// </summary>
    private static int? Resolve(Dictionary<string, int> nodes, Dictionary<string, string> links, string from, string name)
    {
        for (var dir = from; ; dir = ParentFolder(dir))
        {
            var candidate = dir.Length == 0 ? NodeModules + name : $"{dir}/{NodeModules}{name}";
            if (links.TryGetValue(candidate, out var target))
            {
                candidate = target;
            }

            if (nodes.TryGetValue(candidate, out var node))
            {
                return node;
            }

            if (dir.Length == 0)
            {
                return null;
            }
        }
    }

    /// <summary>The folder whose <c>node_modules</c> is searched next: above the package at <paramref name="path"/>.</summary>
    private static string ParentFolder(string path)
    {
        var index = path.LastIndexOf(NodeModules, StringComparison.Ordinal);
        if (index >= 0)
        {
            return index == 0 ? string.Empty : path[..(index - 1)];
        }

        var slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path[..slash];
    }

    /// <summary>v1: nodes are the entries of the nested tree; <c>requires</c> resolves in the entry's own, then enclosing, levels.</summary>
    /// <returns>This level's entries by name.</returns>
    private static Dictionary<string, int> BuildTreeGraph(
        JsonElement tree, HashSet<string> direct, List<Dictionary<string, int>> enclosing, DependencyGraph graph)
    {
        var level = AddTreeLevel(tree, enclosing.Count == 0 ? direct : [], graph);
        List<Dictionary<string, int>> scopes = [level, .. enclosing];
        foreach (var entry in tree.EnumerateObject())
        {
            if (entry.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var own = entry.Value.TryGetProperty("dependencies", out var nested) && nested.ValueKind == JsonValueKind.Object
                ? BuildTreeGraph(nested, direct, scopes, graph)
                : [];

            if (level.TryGetValue(entry.Name, out var parent)
                && entry.Value.TryGetProperty("requires", out var requires) && requires.ValueKind == JsonValueKind.Object)
            {
                AddRequired(parent, requires, [own, .. scopes], graph);
            }
        }

        return level;
    }

    /// <summary>Adds a node for each installed entry of one level of the tree; <paramref name="direct"/> are its roots.</summary>
    private static Dictionary<string, int> AddTreeLevel(JsonElement tree, HashSet<string> direct, DependencyGraph graph)
    {
        var level = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in tree.EnumerateObject())
        {
            if (entry.Value.ValueKind == JsonValueKind.Object
                && entry.Value.TryGetProperty("version", out var versionElement) && versionElement.GetString() is { Length: > 0 } version
                && !version.StartsWith("file:", StringComparison.Ordinal))
            {
                var (name, resolvedVersion) = ParseAlias(entry.Name, version);
                level[entry.Name] = graph.AddNode(Ecosystem.Npm, name, resolvedVersion, direct.Contains(entry.Name));
            }
        }

        return level;
    }

    /// <summary>Links <paramref name="parent"/> to each package it requires, in the first scope that has it.</summary>
    private static void AddRequired(int parent, JsonElement requires, List<Dictionary<string, int>> scopes, DependencyGraph graph)
    {
        foreach (var required in requires.EnumerateObject())
        {
            if (scopes.FirstOrDefault(scope => scope.ContainsKey(required.Name)) is { } scope)
            {
                graph.AddEdge(parent, scope[required.Name]);
            }
        }
    }

    private static IEnumerable<string> DependencyNames(JsonElement package, bool includeDev)
    {
        foreach (var section in (string[])["dependencies", "optionalDependencies", "peerDependencies", "devDependencies"])
        {
            if ((includeDev || section != "devDependencies")
                && package.TryGetProperty(section, out var deps) && deps.ValueKind == JsonValueKind.Object)
            {
                foreach (var dep in deps.EnumerateObject())
                {
                    yield return dep.Name;
                }
            }
        }
    }

    private static void ParsePackagesMap(JsonElement packages, string manifestPath, HashSet<Dependency> results)
    {
        var direct = packages.TryGetProperty("", out var rootPackage)
            ? DeclaredNames(rootPackage)
            : new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in packages.EnumerateObject())
        {
            // "" is the root project; paths outside node_modules are workspace members (local code).
            var index = entry.Name.LastIndexOf(NodeModules, StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            var value = entry.Value;
            if (value.TryGetProperty("link", out var link) && link.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            if (!value.TryGetProperty("version", out var versionElement) || versionElement.GetString() is not { Length: > 0 } version)
            {
                continue;
            }

            // Aliased installs ("foo": "npm:bar@1.0.0") record the real package in "name".
            var name = value.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } realName
                ? realName
                : entry.Name[(index + NodeModules.Length)..];

            // LastIndexOf == 0 means the path is exactly "node_modules/<name>": installed at the top level.
            var isTopLevel = index == 0;
            var installedAs = entry.Name[(index + NodeModules.Length)..];
            results.Add(new Dependency(Ecosystem.Npm, name, version, isTopLevel && direct.Contains(installedAs), manifestPath));
        }
    }

    private static void ParseDependencyTree(
        JsonElement tree, string manifestPath, HashSet<string> direct, bool isTopLevel, HashSet<Dependency> results)
    {
        foreach (var entry in tree.EnumerateObject())
        {
            var value = entry.Value;
            if (value.TryGetProperty("version", out var versionElement) && versionElement.GetString() is { Length: > 0 } version
                && !version.StartsWith("file:", StringComparison.Ordinal))
            {
                var (name, resolvedVersion) = ParseAlias(entry.Name, version);
                results.Add(new Dependency(Ecosystem.Npm, name, resolvedVersion, isTopLevel && direct.Contains(entry.Name), manifestPath));
            }

            if (value.TryGetProperty("dependencies", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                ParseDependencyTree(nested, manifestPath, direct, isTopLevel: false, results);
            }
        }
    }

    /// <summary>v1 records aliases as <c>"version": "npm:real-name@1.2.3"</c>.</summary>
    private static (string Name, string Version) ParseAlias(string name, string version)
    {
        if (version.StartsWith("npm:", StringComparison.Ordinal))
        {
            var spec = version[4..];
            var at = spec.LastIndexOf('@');
            if (at > 0)
            {
                return (spec[..at], spec[(at + 1)..]);
            }
        }

        return (name, version);
    }

    private static HashSet<string> ReadDeclaredNames(string? packageJson, string manifestPath)
    {
        if (string.IsNullOrWhiteSpace(packageJson))
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        try
        {
            using var document = JsonDocument.Parse(packageJson);
            return DeclaredNames(document.RootElement);
        }
        catch (JsonException ex)
        {
            throw new LockfileFormatException($"package.json next to {manifestPath} is not valid JSON.", ex);
        }
    }

    private static HashSet<string> DeclaredNames(JsonElement package)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in (string[])["dependencies", "devDependencies", "optionalDependencies", "peerDependencies"])
        {
            if (package.TryGetProperty(section, out var deps) && deps.ValueKind == JsonValueKind.Object)
            {
                foreach (var dep in deps.EnumerateObject())
                {
                    names.Add(dep.Name);
                }
            }
        }

        return names;
    }
}
