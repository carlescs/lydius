using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads npm <c>package-lock.json</c>. Lockfile versions 2 and 3 use the flat <c>packages</c> map;
/// version 1 uses the nested <c>dependencies</c> tree. Direct dependencies are those declared by the
/// root package (taken from the lockfile's root entry, or the sibling <c>package.json</c> for v1).
/// Each package's own dependencies are resolved to the installed copy Node would load. The same
/// package and version installed in several folders is reported once.
/// </summary>
public static class NpmLockfileParser
{
    public const string FileName = "package-lock.json";

    private const string NodeModules = "node_modules/";

    /// <param name="json">Content of package-lock.json.</param>
    /// <param name="manifestPath">Workspace-relative path, used in results and errors.</param>
    /// <param name="packageJson">Content of the sibling package.json, if any. Only needed for lockfile v1.</param>
    public static IReadOnlyList<Dependency> Parse(string json, string manifestPath, string? packageJson = null)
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
            var results = new Dictionary<(string Name, string Version), Merged>();

            if (root.TryGetProperty("packages", out var packages) && packages.ValueKind == JsonValueKind.Object)
            {
                ParsePackagesMap(packages, results);
            }
            else if (root.TryGetProperty("dependencies", out var tree) && tree.ValueKind == JsonValueKind.Object)
            {
                var direct = ReadDeclaredNames(packageJson, manifestPath);
                ParseDependencyTree(tree, direct, scopes: [], results);
            }
            else
            {
                throw new LockfileFormatException($"{manifestPath} has neither \"packages\" nor \"dependencies\".");
            }

            return [.. results
                .Select(r => new Dependency(Ecosystem.Npm, r.Key.Name, r.Key.Version, r.Value.IsDirect, manifestPath)
                {
                    DependsOn = [.. r.Value.DependsOn.OrderBy(c => c.Name, StringComparer.Ordinal).ThenBy(c => c.Version, StringComparer.Ordinal)],
                })
                .OrderBy(d => d.Name, StringComparer.Ordinal)
                .ThenBy(d => d.Version, StringComparer.Ordinal)];
        }
    }

    /// <summary>The same package and version installed in several places counts once.</summary>
    private sealed class Merged
    {
        public bool IsDirect { get; set; }

        public HashSet<PackageRef> DependsOn { get; } = [];
    }

    private static Merged Add(Dictionary<(string Name, string Version), Merged> results, string name, string version, bool isDirect)
    {
        if (!results.TryGetValue((name, version), out var merged))
        {
            results[(name, version)] = merged = new Merged();
        }

        merged.IsDirect |= isDirect;
        return merged;
    }

    private static void ParsePackagesMap(JsonElement packages, Dictionary<(string Name, string Version), Merged> results)
    {
        var direct = packages.TryGetProperty("", out var rootPackage)
            ? DeclaredNames(rootPackage)
            : new HashSet<string>(StringComparer.Ordinal);

        // Install path -> the package there, for resolving each package's dependencies the way Node does.
        var installed = new Dictionary<string, PackageRef>(StringComparer.Ordinal);
        var entries = new List<(string Path, PackageRef Package, bool IsDirect, JsonElement Value)>();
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
            var package = new PackageRef(name, version);
            installed[entry.Name] = package;
            entries.Add((entry.Name, package, isTopLevel && direct.Contains(installedAs), value));
        }

        foreach (var (path, package, isDirect, value) in entries)
        {
            var merged = Add(results, package.Name, package.Version, isDirect);
            foreach (var required in RequiredNames(value, "dependencies", "optionalDependencies", "peerDependencies"))
            {
                if (Resolve(installed, path, required) is { } child)
                {
                    merged.DependsOn.Add(child);
                }
            }
        }
    }

    /// <summary>
    /// Node's lookup: <c>&lt;path&gt;/node_modules/&lt;name&gt;</c>, then the same in each enclosing
    /// <c>node_modules</c> folder, up to the top level. Null when the package is not installed (an
    /// optional or peer dependency left out, or a link to local code).
    /// </summary>
    private static PackageRef? Resolve(Dictionary<string, PackageRef> installed, string path, string name)
    {
        var folder = path;
        while (true)
        {
            var candidate = folder.Length == 0 ? NodeModules + name : $"{folder}/{NodeModules}{name}";
            if (installed.TryGetValue(candidate, out var found))
            {
                return found;
            }

            if (folder.Length == 0)
            {
                return null;
            }

            // "node_modules/a/node_modules/b" -> "node_modules/a"; "node_modules/a" or a workspace folder -> "".
            var index = folder.LastIndexOf("/" + NodeModules, StringComparison.Ordinal);
            folder = index < 0 ? string.Empty : folder[..index];
        }
    }

    /// <param name="scopes">The enclosing <c>dependencies</c> objects, innermost last, for resolving <c>requires</c>.</param>
    private static void ParseDependencyTree(
        JsonElement tree,
        HashSet<string> direct,
        List<JsonElement> scopes,
        Dictionary<(string Name, string Version), Merged> results)
    {
        var isTopLevel = scopes.Count == 0;
        scopes.Add(tree);
        foreach (var entry in tree.EnumerateObject())
        {
            var value = entry.Value;
            var nested = value.TryGetProperty("dependencies", out var n) && n.ValueKind == JsonValueKind.Object ? n : (JsonElement?)null;
            if (ToPackage(entry.Name, value) is { } package)
            {
                var merged = Add(results, package.Name, package.Version, isTopLevel && direct.Contains(entry.Name));
                foreach (var required in RequiredNames(value, "requires"))
                {
                    if (ResolveInScopes(nested, scopes, required) is { } child)
                    {
                        merged.DependsOn.Add(child);
                    }
                }
            }

            if (nested is { } children)
            {
                ParseDependencyTree(children, direct, scopes, results);
            }
        }

        scopes.RemoveAt(scopes.Count - 1);
    }

    /// <summary>A v1 entry's own nested packages first, then each enclosing level outwards.</summary>
    private static PackageRef? ResolveInScopes(JsonElement? own, List<JsonElement> scopes, string name)
    {
        if (own is { } nested && nested.TryGetProperty(name, out var inOwn))
        {
            return ToPackage(name, inOwn);
        }

        for (var i = scopes.Count - 1; i >= 0; i--)
        {
            if (scopes[i].TryGetProperty(name, out var found))
            {
                return ToPackage(name, found);
            }
        }

        return null;
    }

    private static PackageRef? ToPackage(string installedAs, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object
            && value.TryGetProperty("version", out var versionElement) && versionElement.GetString() is { Length: > 0 } version
            && !version.StartsWith("file:", StringComparison.Ordinal))
        {
            var (name, resolvedVersion) = ParseAlias(installedAs, version);
            return new PackageRef(name, resolvedVersion);
        }

        return null;
    }

    private static IEnumerable<string> RequiredNames(JsonElement package, params string[] sections)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in sections)
        {
            if (package.TryGetProperty(section, out var deps) && deps.ValueKind == JsonValueKind.Object)
            {
                foreach (var dep in deps.EnumerateObject())
                {
                    if (seen.Add(dep.Name))
                    {
                        yield return dep.Name;
                    }
                }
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
