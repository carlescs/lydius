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
    private readonly Dictionary<string, int> typeIndexes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> moduleImports = new(StringComparer.Ordinal);
    private readonly HashSet<string> allModules = new(StringComparer.Ordinal);

    public void AddFile(string path, TsSyntaxTree tree, CancellationToken ct)
    {
        var normalizedPath = path.Replace('\\', '/');
        var module = ModuleOf(normalizedPath);
        allModules.Add(module);

        RecordModuleImports(normalizedPath, module, tree);
        CollectFileTypes(normalizedPath, module, tree, ct);
    }

    private void RecordModuleImports(string normalizedPath, string module, TsSyntaxTree tree)
    {
        if (!moduleImports.TryGetValue(module, out var modDeps))
        {
            modDeps = new HashSet<string>(StringComparer.Ordinal);
            moduleImports[module] = modDeps;
        }

        foreach (var resolved in tree.Imports.Values
            .Select(imported => ResolveModuleRef(normalizedPath, imported.Module))
            .Where(resolved => !string.Equals(resolved, module, StringComparison.Ordinal)))
        {
            modDeps.Add(resolved);
        }
    }

    private void CollectFileTypes(string normalizedPath, string module, TsSyntaxTree tree, CancellationToken ct)
    {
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

            var type = new CollectedType(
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
                ResolveReferencedKeys(normalizedPath, metrics.ReferencedKeys));

            // Declarations with one name merge (an interface and a class, two interfaces), and a.js and a.ts share a key: the class counts.
            if (typeIndexes.TryAdd(type.Key, types.Count))
            {
                types.Add(type);
            }
            else if (types[typeIndexes[type.Key]].Kind == "interface")
            {
                types[typeIndexes[type.Key]] = type;
            }
        }
    }

    private static HashSet<string> ResolveReferencedKeys(string normalizedPath, IEnumerable<string> keys)
    {
        var refTargets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in keys)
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

        return refTargets;
    }

    public UploadedArchitectureMetrics? Build()
    {
        if (types.Count == 0 && allModules.Count == 0)
        {
            return null;
        }

        var (byKey, byModuleAndName, byBareName) = BuildTypeLookups();
        var (afferent, typeEdgeCounts) = ComputeAfferentAndTypeEdges(byKey, byModuleAndName, byBareName);

        var typeResults = BuildTypeResults(afferent);
        var moduleResults = BuildModuleResults();

        if (moduleResults.Count == 0 && typeResults.Count == 0)
        {
            return null;
        }

        var moduleEdges = BuildModuleEdges(moduleResults);
        var typeEdges = typeEdgeCounts
            .Select(kv => new UploadedArchitectureEdge(kv.Key.Source, kv.Key.Target, Language, kv.Value))
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal)
            .ToList();

        return new UploadedArchitectureMetrics(moduleResults, typeResults, moduleEdges, typeEdges);
    }

    private (
        Dictionary<string, CollectedType> ByKey,
        Dictionary<string, List<string>> ByModuleAndName,
        Dictionary<string, List<string>> ByBareName) BuildTypeLookups()
    {
        var byKey = types.ToDictionary(t => t.Key, t => t, StringComparer.Ordinal);
        var byModuleAndName = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var byBareName = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var t in types)
        {
            AddLookupEntry(byModuleAndName, $"{t.Module}:{t.Name}", t.Key);
            AddLookupEntry(byBareName, t.Name, t.Key);
        }

        return (byKey, byModuleAndName, byBareName);
    }

    private static void AddLookupEntry(Dictionary<string, List<string>> map, string lookupKey, string typeKey)
    {
        if (!map.TryGetValue(lookupKey, out var list))
        {
            list = [];
            map[lookupKey] = list;
        }

        list.Add(typeKey);
    }

    private (Dictionary<string, int> Afferent, Dictionary<(string Source, string Target), int> TypeEdgeCounts)
        ComputeAfferentAndTypeEdges(
            Dictionary<string, CollectedType> byKey,
            Dictionary<string, List<string>> byModuleAndName,
            Dictionary<string, List<string>> byBareName)
    {
        var afferent = new Dictionary<string, int>(StringComparer.Ordinal);
        var typeEdgeCounts = new Dictionary<(string Source, string Target), int>();

        foreach (var t in types)
        {
            var hitTargets = ResolveHitTargets(t, byModuleAndName, byBareName);
            RecordTypeHits(t, hitTargets, byKey, afferent, typeEdgeCounts);
        }

        return (afferent, typeEdgeCounts);
    }

    private static HashSet<string> ResolveHitTargets(
        CollectedType t,
        Dictionary<string, List<string>> byModuleAndName,
        Dictionary<string, List<string>> byBareName)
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

        return hitTargets;
    }

    private static void RecordTypeHits(
        CollectedType source,
        HashSet<string> hitTargets,
        Dictionary<string, CollectedType> byKey,
        Dictionary<string, int> afferent,
        Dictionary<(string Source, string Target), int> typeEdgeCounts)
    {
        var sourceTypeId = $"{source.Module}::{source.Name}";
        foreach (var targetKey in hitTargets)
        {
            if (string.Equals(targetKey, source.Key, StringComparison.Ordinal) || !byKey.TryGetValue(targetKey, out var targetType))
            {
                continue;
            }

            afferent[targetKey] = afferent.GetValueOrDefault(targetKey) + 1;
            var targetTypeId = $"{targetType.Module}::{targetType.Name}";
            if (!string.Equals(sourceTypeId, targetTypeId, StringComparison.Ordinal))
            {
                var pair = (sourceTypeId, targetTypeId);
                typeEdgeCounts[pair] = typeEdgeCounts.GetValueOrDefault(pair) + 1;
            }
        }
    }

    private List<UploadedTypeMetrics> BuildTypeResults(Dictionary<string, int> afferent) =>
        types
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

    private List<UploadedModuleMetrics> BuildModuleResults()
    {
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

        return [.. moduleResults
            .OrderByDescending(m => m.Distance)
            .ThenByDescending(m => m.EfferentCoupling)
            .ThenBy(m => m.Name, StringComparer.Ordinal)];
    }

    private List<UploadedArchitectureEdge> BuildModuleEdges(List<UploadedModuleMetrics> moduleResults)
    {
        var moduleSet = moduleResults.Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        return moduleImports
            .Where(kv => moduleSet.Contains(kv.Key))
            .SelectMany(kv => kv.Value
                .Where(target => !string.Equals(kv.Key, target, StringComparison.Ordinal) && moduleSet.Contains(target))
                .Select(target => new UploadedArchitectureEdge(kv.Key, target, Language, 1)))
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal)
            .ToList();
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
