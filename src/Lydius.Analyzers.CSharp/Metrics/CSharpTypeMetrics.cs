using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp.Metrics;

/// <summary>
/// Computes type-level coupling (efferent coupling, Ce) and cohesion (LCOM4) for a single C# type declaration.
/// Shared between the architecture metrics collector and the C# threshold rules.
/// </summary>
public static class CSharpTypeMetrics
{
    /// <summary>Measured coupling and cohesion of one C# type.</summary>
    public sealed record Result(
        int EfferentCoupling,
        int Lcom4,
        int MethodCount,
        int FieldCount,
        IReadOnlySet<INamedTypeSymbol> ReferencedTypes);

    /// <summary>Computes Ce and LCOM4 for <paramref name="type"/> within <paramref name="model"/>.</summary>
    public static Result Analyze(TypeDeclarationSyntax type, SemanticModel model, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(model);

        var typeSymbol = model.GetDeclaredSymbol(type, ct) as INamedTypeSymbol;
        var referenced = CollectReferencedTypes(type, typeSymbol, model, ct);
        var (lcom4, methodCount, fieldCount) = ComputeLcom4(type, model, ct);

        return new Result(referenced.Count, lcom4, methodCount, fieldCount, referenced);
    }

    private static HashSet<INamedTypeSymbol> CollectReferencedTypes(
        TypeDeclarationSyntax type,
        INamedTypeSymbol? self,
        SemanticModel model,
        CancellationToken ct)
    {
        var referenced = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        foreach (var node in type.DescendantNodes(n => n == type || n is not TypeDeclarationSyntax))
        {
            ct.ThrowIfCancellationRequested();
            if (node != type)
            {
                AddReferencedType(ReferencedTypeOf(node, model, ct), self, referenced);
            }
        }

        return referenced;
    }

    private static ITypeSymbol? ReferencedTypeOf(SyntaxNode node, SemanticModel model, CancellationToken ct) => node switch
    {
        TypeSyntax typeSyntax when !typeSyntax.IsVar => model.GetTypeInfo(typeSyntax, ct).Type,
        ObjectCreationExpressionSyntax creation => model.GetTypeInfo(creation, ct).Type,
        ImplicitObjectCreationExpressionSyntax implicitCreation => model.GetTypeInfo(implicitCreation, ct).Type,
        MemberAccessExpressionSyntax access => model.GetSymbolInfo(access.Expression, ct).Symbol as INamedTypeSymbol,
        InvocationExpressionSyntax invocation => (model.GetSymbolInfo(invocation, ct).Symbol as IMethodSymbol)?.ContainingType,
        _ => null,
    };

    private static void AddReferencedType(
        ITypeSymbol? symbol,
        INamedTypeSymbol? self,
        HashSet<INamedTypeSymbol> referenced)
    {
        switch (symbol)
        {
            case IArrayTypeSymbol arr:
                AddReferencedType(arr.ElementType, self, referenced);
                return;
            case IPointerTypeSymbol ptr:
                AddReferencedType(ptr.PointedAtType, self, referenced);
                return;
            case INamedTypeSymbol named:
                AddNamedType(named, self, referenced);
                return;
        }
    }

    private static void AddNamedType(
        INamedTypeSymbol named,
        INamedTypeSymbol? self,
        HashSet<INamedTypeSymbol> referenced)
    {
        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && named.TypeArguments.Length == 1)
        {
            AddReferencedType(named.TypeArguments[0], self, referenced);
            return;
        }

        foreach (var arg in named.TypeArguments)
        {
            AddReferencedType(arg, self, referenced);
        }

        var def = named.OriginalDefinition;
        if (!IsExcludedType(def, self))
        {
            referenced.Add(def);
        }
    }

    private static bool IsExcludedType(INamedTypeSymbol def, INamedTypeSymbol? self)
    {
        if (def.SpecialType != SpecialType.None
            || def.TypeKind is TypeKind.TypeParameter or TypeKind.Dynamic
            || def.IsImplicitClass
            || (self is not null && SymbolEqualityComparer.Default.Equals(def, self.OriginalDefinition)))
        {
            return true;
        }

        return def.TypeKind == TypeKind.Error && (def.Name is "var" or "?" || string.IsNullOrEmpty(def.Name));
    }

    /// <summary>
    /// LCOM4: number of connected components among non-constructor methods of <paramref name="type"/>,
    /// where two methods are connected if they access a common field/auto-property of <paramref name="type"/>
    /// or one calls the other. Returns 0 when the type has no methods or no fields.
    /// </summary>
    private static (int Lcom4, int MethodCount, int FieldCount) ComputeLcom4(
        TypeDeclarationSyntax type,
        SemanticModel model,
        CancellationToken ct)
    {
        var (fields, methods) = CollectMembers(type, model, ct);
        if (methods.Count == 0 || fields.Count == 0)
        {
            return (0, methods.Count, fields.Count);
        }

        if (methods.Count == 1)
        {
            return (1, 1, fields.Count);
        }

        var adjacency = BuildMethodGraph(methods, fields, model, ct);
        return (CountConnectedComponents(adjacency), methods.Count, fields.Count);
    }

    private static (HashSet<ISymbol> Fields, List<(MethodDeclarationSyntax Syntax, IMethodSymbol? Symbol)> Methods) CollectMembers(
        TypeDeclarationSyntax type,
        SemanticModel model,
        CancellationToken ct)
    {
        var fields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var methods = new List<(MethodDeclarationSyntax Syntax, IMethodSymbol? Symbol)>();

        foreach (var member in type.Members)
        {
            ct.ThrowIfCancellationRequested();
            CollectMember(member, fields, methods, model, ct);
        }

        return (fields, methods);
    }

    private static void CollectMember(
        MemberDeclarationSyntax member,
        HashSet<ISymbol> fields,
        List<(MethodDeclarationSyntax Syntax, IMethodSymbol? Symbol)> methods,
        SemanticModel model,
        CancellationToken ct)
    {
        switch (member)
        {
            case FieldDeclarationSyntax fieldDecl:
                foreach (var variable in fieldDecl.Declaration.Variables)
                {
                    if (model.GetDeclaredSymbol(variable, ct) is { } fs)
                    {
                        fields.Add(fs);
                    }
                }
                break;
            case PropertyDeclarationSyntax propDecl when IsAutoProperty(propDecl):
                if (model.GetDeclaredSymbol(propDecl, ct) is { } ps)
                {
                    fields.Add(ps);
                }
                break;
            case MethodDeclarationSyntax methodDecl when methodDecl.Body is not null || methodDecl.ExpressionBody is not null:
                methods.Add((methodDecl, model.GetDeclaredSymbol(methodDecl, ct)));
                break;
        }
    }

    private static HashSet<int>[] BuildMethodGraph(
        List<(MethodDeclarationSyntax Syntax, IMethodSymbol? Symbol)> methods,
        HashSet<ISymbol> fields,
        SemanticModel model,
        CancellationToken ct)
    {
        var methodIndex = IndexMethods(methods);
        var adj = Enumerable.Range(0, methods.Count).Select(_ => new HashSet<int>()).ToArray();
        var fieldToMethods = new Dictionary<ISymbol, List<int>>(SymbolEqualityComparer.Default);

        for (var i = 0; i < methods.Count; i++)
        {
            ScanMethodReferences(i, methods[i].Syntax, fields, methodIndex, fieldToMethods, adj, model, ct);
        }

        ConnectSharedFieldUsers(fieldToMethods, adj);
        return adj;
    }

    private static Dictionary<IMethodSymbol, int> IndexMethods(
        List<(MethodDeclarationSyntax Syntax, IMethodSymbol? Symbol)> methods)
    {
        var index = new Dictionary<IMethodSymbol, int>(SymbolEqualityComparer.Default);
        for (var i = 0; i < methods.Count; i++)
        {
            if (methods[i].Symbol is { } sym)
            {
                index[sym] = i;
            }
        }

        return index;
    }

    private static void ScanMethodReferences(
        int methodIdx,
        MethodDeclarationSyntax syntax,
        HashSet<ISymbol> fields,
        Dictionary<IMethodSymbol, int> methodIndex,
        Dictionary<ISymbol, List<int>> fieldToMethods,
        HashSet<int>[] adj,
        SemanticModel model,
        CancellationToken ct)
    {
        foreach (var id in syntax.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var sym = model.GetSymbolInfo(id, ct).Symbol;
            if (sym is not null && fields.Contains(sym))
            {
                AddFieldUser(fieldToMethods, sym, methodIdx);
            }
            else if (sym is IMethodSymbol called && methodIndex.TryGetValue(called, out var j) && j != methodIdx)
            {
                adj[methodIdx].Add(j);
                adj[j].Add(methodIdx);
            }
        }
    }

    private static void AddFieldUser(Dictionary<ISymbol, List<int>> fieldToMethods, ISymbol field, int methodIdx)
    {
        if (!fieldToMethods.TryGetValue(field, out var list))
        {
            list = [];
            fieldToMethods[field] = list;
        }

        list.Add(methodIdx);
    }

    private static void ConnectSharedFieldUsers(Dictionary<ISymbol, List<int>> fieldToMethods, HashSet<int>[] adj)
    {
        foreach (var list in fieldToMethods.Values)
        {
            for (var k = 1; k < list.Count; k++)
            {
                var a = list[0];
                var b = list[k];
                if (a != b)
                {
                    adj[a].Add(b);
                    adj[b].Add(a);
                }
            }
        }
    }

    private static int CountConnectedComponents(HashSet<int>[] adj)
    {
        var visited = new bool[adj.Length];
        var components = 0;
        var queue = new Queue<int>();

        for (var i = 0; i < adj.Length; i++)
        {
            if (visited[i])
            {
                continue;
            }

            components++;
            TraverseComponent(i, adj, visited, queue);
        }

        return components;
    }

    private static void TraverseComponent(int start, HashSet<int>[] adj, bool[] visited, Queue<int> queue)
    {
        visited[start] = true;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            foreach (var next in adj[cur])
            {
                if (!visited[next])
                {
                    visited[next] = true;
                    queue.Enqueue(next);
                }
            }
        }
    }

    private static bool IsAutoProperty(PropertyDeclarationSyntax prop) =>
        prop.ExpressionBody is null
        && prop.AccessorList is not null
        && prop.AccessorList.Accessors.All(a => a.Body is null && a.ExpressionBody is null);
}
