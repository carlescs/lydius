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
    /// LCOM4: number of connected components among the methods of <paramref name="type"/> (constructors left out), where
    /// two methods are connected if they use a common field, auto-property or primary-constructor parameter of
    /// <paramref name="type"/>, or one calls the other (generic methods included). Properties with a body take part as
    /// methods when they use such state or another member, so a field read through a property connects the methods that
    /// use either; a property that uses neither (a constant) is left out. Returns 0 when the type has no methods or no fields.
    /// </summary>
    private static (int Lcom4, int MethodCount, int FieldCount) ComputeLcom4(
        TypeDeclarationSyntax type,
        SemanticModel model,
        CancellationToken ct)
    {
        var (fields, members) = CollectMembers(type, model, ct);
        var graph = BuildMemberGraph(members, fields, model, ct);

        // Properties with a body bridge methods; one that uses no state and no other member is not a responsibility.
        var counted = Enumerable.Range(0, members.Count)
            .Where(i => !members[i].IsProperty || graph.UsesState[i] || graph.Adjacency[i].Count > 0)
            .ToList();
        if (counted.Count == 0 || fields.Count == 0)
        {
            return (0, counted.Count, fields.Count);
        }

        return (CountConnectedComponents(graph.Adjacency, counted), counted.Count, fields.Count);
    }

    /// <summary>A method, or a property with a body, of the measured type.</summary>
    private sealed record Member(SyntaxNode Syntax, ISymbol? Symbol, bool IsProperty);

    private sealed record MemberGraph(HashSet<int>[] Adjacency, bool[] UsesState);

    private static (HashSet<ISymbol> Fields, List<Member> Members) CollectMembers(
        TypeDeclarationSyntax type,
        SemanticModel model,
        CancellationToken ct)
    {
        var fields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var members = new List<Member>();

        CollectPrimaryConstructorState(type, model, fields, ct);
        foreach (var member in type.Members)
        {
            ct.ThrowIfCancellationRequested();
            CollectMember(member, fields, members, model, ct);
        }

        return (fields, members);
    }

    /// <summary>
    /// Primary-constructor parameters are state the methods share, like fields. In a record they are positional
    /// properties instead, which is what the methods' references resolve to.
    /// </summary>
    private static void CollectPrimaryConstructorState(
        TypeDeclarationSyntax type,
        SemanticModel model,
        HashSet<ISymbol> fields,
        CancellationToken ct)
    {
        if (type.ParameterList is not { } parameters)
        {
            return;
        }

        var self = model.GetDeclaredSymbol(type, ct) as INamedTypeSymbol;
        foreach (var parameter in parameters.Parameters)
        {
            if (model.GetDeclaredSymbol(parameter, ct) is not { } symbol)
            {
                continue;
            }

            var positional = type is RecordDeclarationSyntax && self is not null
                ? self.GetMembers(symbol.Name).OfType<IPropertySymbol>().FirstOrDefault()
                : null;
            fields.Add((ISymbol?)positional ?? symbol);
        }
    }

    private static void CollectMember(
        MemberDeclarationSyntax member,
        HashSet<ISymbol> fields,
        List<Member> members,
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
            case PropertyDeclarationSyntax propDecl:
                members.Add(new Member(propDecl, model.GetDeclaredSymbol(propDecl, ct), IsProperty: true));
                break;
            case MethodDeclarationSyntax methodDecl when methodDecl.Body is not null || methodDecl.ExpressionBody is not null:
                members.Add(new Member(methodDecl, model.GetDeclaredSymbol(methodDecl, ct), IsProperty: false));
                break;
        }
    }

    private static MemberGraph BuildMemberGraph(
        List<Member> members,
        HashSet<ISymbol> fields,
        SemanticModel model,
        CancellationToken ct)
    {
        var memberIndex = IndexMembers(members);
        var graph = new MemberGraph(
            [.. Enumerable.Range(0, members.Count).Select(_ => new HashSet<int>())],
            new bool[members.Count]);
        var fieldToMembers = new Dictionary<ISymbol, List<int>>(SymbolEqualityComparer.Default);
        var scan = new MemberScan(fields, memberIndex, fieldToMembers, graph);

        for (var i = 0; i < members.Count; i++)
        {
            ScanMemberReferences(i, members[i].Syntax, scan, model, ct);
        }

        ConnectSharedFieldUsers(fieldToMembers, graph.Adjacency);
        return graph;
    }

    private static Dictionary<ISymbol, int> IndexMembers(List<Member> members)
    {
        var index = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
        for (var i = 0; i < members.Count; i++)
        {
            if (members[i].Symbol is { } sym)
            {
                index[sym] = i;
            }
        }

        return index;
    }

    /// <summary>What scanning a type's members reads (its state and members) and fills (who uses what).</summary>
    private sealed record MemberScan(
        HashSet<ISymbol> Fields,
        Dictionary<ISymbol, int> MemberIndex,
        Dictionary<ISymbol, List<int>> FieldToMembers,
        MemberGraph Graph);

    private static void ScanMemberReferences(int memberIdx, SyntaxNode syntax, MemberScan scan, SemanticModel model, CancellationToken ct)
    {
        var (fields, memberIndex, fieldToMembers, graph) = scan;
        // SimpleNameSyntax covers plain names and generic ones (Get<T>()); OriginalDefinition maps a call of a generic
        // method back to its declaration.
        foreach (var name in syntax.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (model.GetSymbolInfo(name, ct).Symbol?.OriginalDefinition is not { } sym)
            {
                continue;
            }

            if (fields.Contains(sym))
            {
                graph.UsesState[memberIdx] = true;
                AddFieldUser(fieldToMembers, sym, memberIdx);
            }
            else if (memberIndex.TryGetValue(sym, out var j) && j != memberIdx)
            {
                graph.Adjacency[memberIdx].Add(j);
                graph.Adjacency[j].Add(memberIdx);
            }
        }
    }

    private static void AddFieldUser(Dictionary<ISymbol, List<int>> fieldToMembers, ISymbol field, int memberIdx)
    {
        if (!fieldToMembers.TryGetValue(field, out var list))
        {
            list = [];
            fieldToMembers[field] = list;
        }

        list.Add(memberIdx);
    }

    private static void ConnectSharedFieldUsers(Dictionary<ISymbol, List<int>> fieldToMembers, HashSet<int>[] adj)
    {
        foreach (var list in fieldToMembers.Values)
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

    private static int CountConnectedComponents(HashSet<int>[] adj, List<int> nodes)
    {
        var visited = new bool[adj.Length];
        var components = 0;
        var queue = new Queue<int>();

        foreach (var i in nodes)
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
