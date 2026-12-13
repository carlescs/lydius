using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Contracts;

namespace Lydius.Analyzers.TypeScript.Metrics;

/// <summary>
/// Collects per-file TypeScript/JavaScript types and module imports during <see cref="TypeScriptAnalyzer.ScanAsync"/>
/// and computes workspace-wide coupling (Ca, Ce, Instability, Abstractness, Distance) and cohesion (LCOM4).
/// </summary>
internal sealed class TsArchitectureCollector
{
    public const string Language = "typescript";

    private sealed record CollectedType(
        string Key,
        string Name,
        string Module,
        string FilePath,
        int Line,
        string Kind,
        bool IsAbstract,
        int MethodCount,
        int FieldCount,
        int EfferentCoupling,
        int Lcom4,
        HashSet<string> ReferencedModulesOrKeys);

    private readonly List<CollectedType> types = [];
    private readonly Dictionary<string, HashSet<string>> moduleImports = new(StringComparer.Ordinal);
    private readonly HashSet<string> allModules = new(StringComparer.Ordinal);

    public void AddFile(string path, TsSyntaxTree tree, CancellationToken ct)
    {
        var normalizedPath = path.Replace('\\', '/');
        var module = ModuleOf(normalizedPath);
        allModules.Add(module);

        if (!moduleImports.TryGetValue(module, out var modDeps))
        {
            modDeps = new HashSet<string>(StringComparer.Ordinal);
            moduleImports[module] = modDeps;
        }

        foreach (var imported in tree.Imports.Values)
        {
            var resolved = ResolveModuleRef(normalizedPath, imported.Module);
            if (!string.Equals(resolved, module, StringComparison.Ordinal))
            {
                modDeps.Add(resolved);
            }
        }

        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (node.Kind is not ("class_declaration" or "abstract_class_declaration" or "interface_declaration"))
            {
                continue;
            }

            var name = node.Field("name")?.Text;
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            var metrics = TsTypeMetrics.Analyze(node, tree, ct);
            var isAbstract = node.Kind is "interface_declaration" or "abstract_class_declaration";
            var kind = node.Kind switch
            {
                "interface_declaration" => "interface",
                "abstract_class_declaration" => "abstract class",
                _ => "class",
            };

            var refTargets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in metrics.ReferencedKeys)
            {
                var colon = r.IndexOf(':', StringComparison.Ordinal);
                if (colon > 0)
                {
                    var spec = r[..colon];
                    var sym = r[(colon + 1)..];
                    var resolvedMod = ResolveModuleRef(normalizedPath, spec);
                    refTargets.Add($"{resolvedMod}:{sym}");
                }
                else
                {
                    refTargets.Add(r);
                }
            }

            types.Add(new CollectedType(
                $"{NoExt(normalizedPath)}:{name}",
                name,
                module,
                normalizedPath,
                node.StartLine,
                kind,
                isAbstract,
                metrics.MethodCount,
                metrics.FieldCount,
                metrics.EfferentCoupling,
                metrics.Lcom4,
                refTargets));
        }
    }

    public UploadedArchitectureMetrics? Build()
    {
        if (types.Count == 0 && allModules.Count == 0)
        {
            return null;
        }

        // Map exported/declared type names and module:name to CollectedType keys for Ca calculation.
        var byKey = types.ToDictionary(t => t.Key, t => t, StringComparer.Ordinal);
        var byModuleAndName = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var byBareName = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var t in types)
        {
            var modNameKey = $"{t.Module}:{t.Name}";
            if (!byModuleAndName.TryGetValue(modNameKey, out var ml))
            {
                ml = [];
                byModuleAndName[modNameKey] = ml;
            }
            ml.Add(t.Key);

            if (!byBareName.TryGetValue(t.Name, out var bl))
            {
                bl = [];
                byBareName[t.Name] = bl;
            }
            bl.Add(t.Key);
        }

        var afferent = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var t in types)
        {
            var hitTargets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in t.ReferencedModulesOrKeys)
            {
                if (byModuleAndName.TryGetValue(r, out var matchedMod))
                {
                    foreach (var k in matchedMod)
                    {
                        hitTargets.Add(k);
                    }
                }
                else if (byBareName.TryGetValue(r, out var matchedBare) && matchedBare.Count == 1)
                {
                    hitTargets.Add(matchedBare[0]);
                }
            }

            foreach (var targetKey in hitTargets)
            {
                if (!string.Equals(targetKey, t.Key, StringComparison.Ordinal) && byKey.ContainsKey(targetKey))
                {
                    afferent[targetKey] = afferent.GetValueOrDefault(targetKey) + 1;
                }
            }
        }

        var typeResults = types
            .Select(t =>
            {
                var ca = afferent.GetValueOrDefault(t.Key);
                var ce = t.EfferentCoupling;
                var instability = ca + ce == 0 ? 0.0 : Math.Round((double)ce / (ca + ce), 3);
                return new UploadedTypeMetrics(
                    t.Name,
                    t.Module,
                    t.FilePath,
                    t.Line,
                    Language,
                    t.Kind,
                    t.MethodCount,
                    t.FieldCount,
                    ca,
                    ce,
                    instability,
                    t.Lcom4);
            })
            .OrderByDescending(t => t.EfferentCoupling)
            .ThenByDescending(t => t.Lcom4)
            .ThenBy(t => t.FilePath, StringComparer.Ordinal)
            .ThenBy(t => t.Line)
            .ToList();

        var typesByModule = types.GroupBy(t => t.Module, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

        var moduleResults = new List<UploadedModuleMetrics>();
        foreach (var mod in allModules)
        {
            var modTypes = typesByModule.GetValueOrDefault(mod) ?? [];
            var ce = moduleImports.GetValueOrDefault(mod)?.Count ?? 0;
            var ca = moduleImports.Count(kv => !string.Equals(kv.Key, mod, StringComparison.Ordinal) && kv.Value.Contains(mod));

            if (modTypes.Count == 0 && ca == 0 && ce == 0)
            {
                continue;
            }

            var typeCount = modTypes.Count;
            var abstractCount = modTypes.Count(t => t.IsAbstract);
            var instability = ca + ce == 0 ? 0.0 : Math.Round((double)ce / (ca + ce), 3);
            var abstractness = typeCount == 0 ? 0.0 : Math.Round((double)abstractCount / typeCount, 3);
            var distance = Math.Round(Math.Abs(abstractness + instability - 1.0), 3);

            moduleResults.Add(new UploadedModuleMetrics(
                mod,
                Language,
                typeCount,
                abstractCount,
                ca,
                ce,
                instability,
                abstractness,
                distance));
        }

        moduleResults = [.. moduleResults
            .OrderByDescending(m => m.Distance)
            .ThenByDescending(m => m.EfferentCoupling)
            .ThenBy(m => m.Name, StringComparer.Ordinal)];

        return moduleResults.Count == 0 && typeResults.Count == 0
            ? null
            : new UploadedArchitectureMetrics(moduleResults, typeResults);
    }

    private static string ModuleOf(string normalizedPath)
    {
        var slash = normalizedPath.LastIndexOf('/');
        return slash > 0 ? normalizedPath[..slash] : "(root)";
    }

    private static string NoExt(string normalizedPath)
    {
        var dot = normalizedPath.LastIndexOf('.');
        var slash = normalizedPath.LastIndexOf('/');
        return dot > slash ? normalizedPath[..dot] : normalizedPath;
    }

    private static string ResolveModuleRef(string fromFilePath, string specifier)
    {
        if (!specifier.StartsWith("./", StringComparison.Ordinal) && !specifier.StartsWith("../", StringComparison.Ordinal))
        {
            return specifier;
        }

        var fromDir = ModuleOf(fromFilePath);
        var parts = fromDir == "(root)" ? new List<string>() : [.. fromDir.Split('/')];
        foreach (var seg in specifier.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seg == ".")
            {
                continue;
            }

            if (seg == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else
            {
                parts.Add(seg);
            }
        }

        // If the specifier pointed to a file inside a directory (e.g. ../domain/order), its module is its parent directory
        // unless it's a directory barrel; stripping the last segment when there are >1 segments approximates the module folder.
        if (parts.Count > 1)
        {
            return string.Join('/', parts.Take(parts.Count - 1));
        }

        return parts.Count == 1 ? parts[0] : "(root)";
    }
}
