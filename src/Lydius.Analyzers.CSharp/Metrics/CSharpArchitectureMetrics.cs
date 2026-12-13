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

        var collected = new Dictionary<string, CollectedType>(StringComparer.Ordinal);
        var seenTrees = new HashSet<string>(StringComparer.Ordinal);

        foreach (var unit in loaded.Units)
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

                    var metrics = CSharpTypeMetrics.Analyze(typeDecl, model, ct);
                    var ns = symbol.ContainingNamespace is { IsGlobalNamespace: false } cns
                        ? cns.ToDisplayString()
                        : "(global)";

                    var isAbstract = typeDecl is InterfaceDeclarationSyntax
                        || symbol.IsAbstract;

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
                    var refKeys = new HashSet<string>(
                        metrics.ReferencedTypes.Select(KeyOf),
                        StringComparer.Ordinal);

                    collected[key] = new CollectedType(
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
            }
        }

        if (collected.Count == 0)
        {
            return null;
        }

        // Compute afferent coupling (Ca) across workspace types.
        var afferent = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var t in collected.Values)
        {
            foreach (var refKey in t.ReferencedKeys)
            {
                if (!string.Equals(refKey, t.Key, StringComparison.Ordinal) && collected.ContainsKey(refKey))
                {
                    afferent[refKey] = afferent.GetValueOrDefault(refKey) + 1;
                }
            }
        }

        var typeResults = collected.Values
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

        // Compute namespace-level coupling, abstractness, instability, and distance from main sequence.
        var byNamespace = collected.Values.GroupBy(t => t.Namespace, StringComparer.Ordinal);
        var moduleResults = new List<UploadedModuleMetrics>();

        foreach (var group in byNamespace)
        {
            var ns = group.Key;
            var members = group.ToList();
            var memberKeys = members.Select(m => m.Key).ToHashSet(StringComparer.Ordinal);

            var externalEfferent = new HashSet<string>(StringComparer.Ordinal);
            foreach (var m in members)
            {
                foreach (var r in m.ReferencedKeys)
                {
                    if (!memberKeys.Contains(r))
                    {
                        externalEfferent.Add(r);
                    }
                }
            }

            var externalAfferent = 0;
            foreach (var other in collected.Values)
            {
                if (memberKeys.Contains(other.Key))
                {
                    continue;
                }

                if (other.ReferencedKeys.Any(memberKeys.Contains))
                {
                    externalAfferent++;
                }
            }

            var typeCount = members.Count;
            var abstractCount = members.Count(m => m.IsAbstract);
            var ce = externalEfferent.Count;
            var ca = externalAfferent;
            var instability = ca + ce == 0 ? 0.0 : Math.Round((double)ce / (ca + ce), 3);
            var abstractness = typeCount == 0 ? 0.0 : Math.Round((double)abstractCount / typeCount, 3);
            var distance = Math.Round(Math.Abs(abstractness + instability - 1.0), 3);

            moduleResults.Add(new UploadedModuleMetrics(
                ns,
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

        return new UploadedArchitectureMetrics(moduleResults, typeResults);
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
