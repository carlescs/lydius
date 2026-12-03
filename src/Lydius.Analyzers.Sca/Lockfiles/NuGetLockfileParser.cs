using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>
/// Reads NuGet <c>packages.lock.json</c> (lock file versions 1 and 2). Packages are listed per target
/// framework (and runtime); they are merged, and a package is direct if any target references it directly.
/// A package's own dependencies resolve to the version the same target installs.
/// </summary>
public static class NuGetLockfileParser
{
    public const string FileName = "packages.lock.json";

    public static IReadOnlyList<Dependency> Parse(string json, string manifestPath)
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

            // Name comparison is case-insensitive, as in NuGet. The first spelling seen is kept.
            var packages = new Dictionary<(string Name, string Version), Merged>(NameVersionComparer.Instance);

            foreach (var target in targets.EnumerateObject())
            {
                if (target.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                // What this target installs: package name -> its entry, for resolving dependencies.
                var installed = new Dictionary<string, (string Name, string Version)>(StringComparer.OrdinalIgnoreCase);
                var entries = new List<(string Name, string Version, bool IsDirect, JsonElement Value)>();
                foreach (var package in target.Value.EnumerateObject())
                {
                    if (package.Value.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    var type = package.Value.TryGetProperty("type", out var t) ? t.GetString() : null;
                    var resolved = package.Value.TryGetProperty("resolved", out var r) ? r.GetString() : null;

                    // "Project" entries are project references inside the same repo, not packages.
                    if (string.Equals(type, "Project", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(resolved))
                    {
                        continue;
                    }

                    var key = (package.Name, resolved);
                    var name = packages.TryGetValue(key, out var seen) ? seen.Name : package.Name;
                    installed[package.Name] = (name, resolved);
                    entries.Add((name, resolved, string.Equals(type, "Direct", StringComparison.OrdinalIgnoreCase), package.Value));
                    if (seen is null)
                    {
                        packages[key] = new Merged(name);
                    }
                }

                foreach (var (name, version, isDirect, value) in entries)
                {
                    var merged = packages[(name, version)];
                    merged.IsDirect |= isDirect;
                    if (value.TryGetProperty("dependencies", out var children) && children.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var child in children.EnumerateObject())
                        {
                            if (installed.TryGetValue(child.Name, out var installedChild))
                            {
                                merged.DependsOn.Add(new PackageRef(installedChild.Name, installedChild.Version));
                            }
                        }
                    }
                }
            }

            return [.. packages
                .Select(p => new Dependency(Ecosystem.NuGet, p.Value.Name, p.Key.Version, p.Value.IsDirect, manifestPath)
                {
                    DependsOn = [.. p.Value.DependsOn
                        .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(c => c.Version, StringComparer.Ordinal)],
                })
                .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(d => d.Version, StringComparer.Ordinal)];
        }
    }

    private sealed class Merged(string name)
    {
        public string Name { get; } = name;

        public bool IsDirect { get; set; }

        public HashSet<PackageRef> DependsOn { get; } = new(PackageRefComparer.Instance);
    }

    private sealed class NameVersionComparer : IEqualityComparer<(string Name, string Version)>
    {
        public static readonly NameVersionComparer Instance = new();

        public bool Equals((string Name, string Version) x, (string Name, string Version) y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Name, y.Name) && StringComparer.OrdinalIgnoreCase.Equals(x.Version, y.Version);

        public int GetHashCode((string Name, string Version) obj) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Version));
    }

    private sealed class PackageRefComparer : IEqualityComparer<PackageRef>
    {
        public static readonly PackageRefComparer Instance = new();

        public bool Equals(PackageRef? x, PackageRef? y) =>
            x is not null && y is not null && NameVersionComparer.Instance.Equals((x.Name, x.Version), (y.Name, y.Version));

        public int GetHashCode(PackageRef obj) => NameVersionComparer.Instance.GetHashCode((obj.Name, obj.Version));
    }
}
