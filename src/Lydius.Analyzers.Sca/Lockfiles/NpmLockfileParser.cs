using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads npm <c>package-lock.json</c>. Lockfile versions 2 and 3 use the flat <c>packages</c> map;
/// version 1 uses the nested <c>dependencies</c> tree. Direct dependencies are those declared by the
/// root package (taken from the lockfile's root entry, or the sibling <c>package.json</c> for v1).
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
            var results = new HashSet<Dependency>();

            if (root.TryGetProperty("packages", out var packages) && packages.ValueKind == JsonValueKind.Object)
            {
                ParsePackagesMap(packages, manifestPath, results);
            }
            else if (root.TryGetProperty("dependencies", out var tree) && tree.ValueKind == JsonValueKind.Object)
            {
                var direct = ReadDeclaredNames(packageJson, manifestPath);
                ParseDependencyTree(tree, manifestPath, direct, isTopLevel: true, results);
            }
            else
            {
                throw new LockfileFormatException($"{manifestPath} has neither \"packages\" nor \"dependencies\".");
            }

            return [.. results.OrderBy(d => d.Name, StringComparer.Ordinal).ThenBy(d => d.Version, StringComparer.Ordinal)];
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
