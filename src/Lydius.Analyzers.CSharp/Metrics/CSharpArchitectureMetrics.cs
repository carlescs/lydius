using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Workspace = Lydius.Core.Analysis.Workspace;

namespace Lydius.Analyzers.CSharp.Metrics;

/// <summary>
/// Computes workspace-wide C# coupling (Ca, Ce, Instability) and cohesion (LCOM4) at both type
/// and namespace level from the loaded Roslyn compilations.
/// </summary>
internal static class CSharpArchitectureMetrics
{
    public const string Language = "csharp";

    private sealed record CollectedType(
        string Key,
        string Name,
        string Namespace,
        string FilePath,
        int Line,
        string Kind,
        bool IsAbstract,
        int MethodCount,
        int FieldCount,
        int EfferentCoupling,
        int Lcom4,
        HashSet<string> ReferencedKeys);

    public static async Task<UploadedArchitectureMetrics?> ComputeAsync(
        LoadResult loaded,
        Workspace workspace,
        Func<SyntaxNode, bool> isGenerated,
        CancellationToken ct)
    {
        if (loaded.Units.Count == 0)
        {
            return null;
        }

        var collected = await CollectTypesAsync(loaded, workspace, isGenerated, ct);
        if (collected.Count == 0)
        {
            return null;
        }

        var afferent = ComputeAfferentCounts(collected);
        var typeResults = BuildTypeResults(collected.Values, afferent);
        var moduleResults = BuildModuleResults(collected.Values);
        var (moduleEdges, typeEdges) = BuildEdges(collected);

        return new UploadedArchitectureMetrics(moduleResults, typeResults, moduleEdges, typeEdges);
    }

    private static async Task<Dictionary<string, CollectedType>> CollectTypesAsync(
        LoadResult loaded,
        Workspace workspace,
        Func<SyntaxNode, bool> isGenerated,
        CancellationToken ct)
    {
        var collected = new Dictionary<string, CollectedType>(StringComparer.Ordinal);
        var seenTrees = new HashSet<string>(StringComparer.Ordinal);

        foreach (var unit in loaded.Units)
        {
            await CollectUnitTypesAsync(unit, workspace, isGenerated, seenTrees, collected, ct);
        }

        return collected;
    }

    private static async Task CollectUnitTypesAsync(
        AnalysisUnit unit,
        Workspace workspace,
        Func<SyntaxNode, bool> isGenerated,
        HashSet<string> seenTrees,
        Dictionary<string, CollectedType> collected,
        CancellationToken ct)
    {
        foreach (var tree in unit.Trees)
        {
            ct.ThrowIfCancellationRequested();
            var path = workspace.GetRelativePath(tree.FilePath);
            if (!seenTrees.Add(path))
            {
                continue;
            }

            var root = await tree.GetRootAsync(ct);
            if (isGenerated(root))
            {
                continue;
            }

            var model = unit.Compilation.GetSemanticModel(tree);
            CollectTreeTypes(root, model, path, collected, ct);
        }
    }

    private static void CollectTreeTypes(
        SyntaxNode root,
        SemanticModel model,
        string path,
        Dictionary<string, CollectedType> collected,
        CancellationToken ct)
    {
        foreach (var typeDecl in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var symbol = model.GetDeclaredSymbol(typeDecl, ct) as INamedTypeSymbol;
            if (symbol is null)
            {
                continue;
            }

            var key = KeyOf(symbol);
            if (collected.ContainsKey(key))
            {
                // Partial class in multiple files: keep first declaration site, or merge if needed.
                continue;
            }

            collected[key] = AnalyzeType(typeDecl, symbol, key, model, path, ct);
        }
    }

    private static CollectedType AnalyzeType(
        TypeDeclarationSyntax typeDecl,
        INamedTypeSymbol symbol,
        string key,
        SemanticModel model,
        string path,
        CancellationToken ct)
    {
        var metrics = CSharpTypeMetrics.Analyze(typeDecl, model, ct);
        var ns = symbol.ContainingNamespace is { IsGlobalNamespace: false } cns
            ? cns.ToDisplayString()
            : "(global)";

        var isAbstract = typeDecl is InterfaceDeclarationSyntax || symbol.IsAbstract;
        var kind = typeDecl switch
        {
            InterfaceDeclarationSyntax => "interface",
            RecordDeclarationSyntax r when r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "record struct",
            RecordDeclarationSyntax => "record",
            StructDeclarationSyntax => "struct",
            _ when isAbstract => "abstract class",
            _ => "class",
        };

        var line = typeDecl.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        var refKeys = new HashSet<string>(metrics.ReferencedTypes.Select(KeyOf), StringComparer.Ordinal);

        return new CollectedType(
            key,
            TypeNameOf(symbol),
            ns,
            path,
            line,
            kind,
            isAbstract,
            metrics.MethodCount,
            metrics.FieldCount,
            metrics.EfferentCoupling,
            metrics.Lcom4,
            refKeys);
    }

    private static Dictionary<string, int> ComputeAfferentCounts(Dictionary<string, CollectedType> collected)
    {
        var afferent = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var t in collected.Values)
        {
            foreach (var refKey in t.ReferencedKeys.Where(r =>
                !string.Equals(r, t.Key, StringComparison.Ordinal) && collected.ContainsKey(r)))
            {
                afferent[refKey] = afferent.GetValueOrDefault(refKey) + 1;
            }
        }

        return afferent;
    }

    private static List<UploadedTypeMetrics> BuildTypeResults(
        IEnumerable<CollectedType> types,
        Dictionary<string, int> afferent) =>
        types
            .Select(t =>
            {
                var ca = afferent.GetValueOrDefault(t.Key);
                var ce = t.EfferentCoupling;
                var instability = ca + ce == 0 ? 0.0 : Math.Round((double)ce / (ca + ce), 3);
                return new UploadedTypeMetrics(
                    t.Name,
                    t.Namespace,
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

    private static List<UploadedModuleMetrics> BuildModuleResults(IReadOnlyCollection<CollectedType> allTypes)
    {
        var moduleResults = new List<UploadedModuleMetrics>();
        foreach (var group in allTypes.GroupBy(t => t.Namespace, StringComparer.Ordinal))
        {
            var members = group.ToList();
            var memberKeys = members.Select(m => m.Key).ToHashSet(StringComparer.Ordinal);

            var ce = members
                .SelectMany(m => m.ReferencedKeys)
                .Where(r => !memberKeys.Contains(r))
                .Distinct(StringComparer.Ordinal)
                .Count();

            var ca = allTypes.Count(other =>
                !memberKeys.Contains(other.Key) && other.ReferencedKeys.Any(memberKeys.Contains));

            var typeCount = members.Count;
            var abstractCount = members.Count(m => m.IsAbstract);
            var instability = ca + ce == 0 ? 0.0 : Math.Round((double)ce / (ca + ce), 3);
            var abstractness = typeCount == 0 ? 0.0 : Math.Round((double)abstractCount / typeCount, 3);
            var distance = Math.Round(Math.Abs(abstractness + instability - 1.0), 3);

            moduleResults.Add(new UploadedModuleMetrics(
                group.Key,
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

    private static (List<UploadedArchitectureEdge> ModuleEdges, List<UploadedArchitectureEdge> TypeEdges) BuildEdges(
        Dictionary<string, CollectedType> collected)
    {
        var moduleEdgeCounts = new Dictionary<(string Source, string Target), int>();
        var typeEdgeCounts = new Dictionary<(string Source, string Target), int>();

        foreach (var t in collected.Values)
        {
            RecordTypeEdges(t, collected, moduleEdgeCounts, typeEdgeCounts);
        }

        var moduleEdges = moduleEdgeCounts
            .Select(kv => new UploadedArchitectureEdge(kv.Key.Source, kv.Key.Target, Language, kv.Value))
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal)
            .ToList();

        var typeEdges = typeEdgeCounts
            .Select(kv => new UploadedArchitectureEdge(kv.Key.Source, kv.Key.Target, Language, kv.Value))
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal)
            .ToList();

        return (moduleEdges, typeEdges);
    }

    private static void RecordTypeEdges(
        CollectedType source,
        Dictionary<string, CollectedType> collected,
        Dictionary<(string Source, string Target), int> moduleEdgeCounts,
        Dictionary<(string Source, string Target), int> typeEdgeCounts)
    {
        var sourceTypeId = $"{source.Namespace}::{source.Name}";
        foreach (var refKey in source.ReferencedKeys)
        {
            if (string.Equals(refKey, source.Key, StringComparison.Ordinal) || !collected.TryGetValue(refKey, out var target))
            {
                continue;
            }

            var targetTypeId = $"{target.Namespace}::{target.Name}";
            if (!string.Equals(sourceTypeId, targetTypeId, StringComparison.Ordinal))
            {
                var typePair = (sourceTypeId, targetTypeId);
                typeEdgeCounts[typePair] = typeEdgeCounts.GetValueOrDefault(typePair) + 1;
            }

            if (!string.Equals(source.Namespace, target.Namespace, StringComparison.Ordinal))
            {
                var modPair = (source.Namespace, target.Namespace);
                moduleEdgeCounts[modPair] = moduleEdgeCounts.GetValueOrDefault(modPair) + 1;
            }
        }
    }

    private static string KeyOf(INamedTypeSymbol symbol) =>
        symbol.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static string TypeNameOf(INamedTypeSymbol symbol)
    {
        var parts = new Stack<string>();
        for (var cur = symbol; cur is not null; cur = cur.ContainingType)
        {
            parts.Push(cur.Arity > 0 ? $"{cur.Name}`{cur.Arity}" : cur.Name);
        }

        return string.Join(".", parts);
    }
}
