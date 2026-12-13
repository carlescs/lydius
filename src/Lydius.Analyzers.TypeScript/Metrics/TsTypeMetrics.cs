using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Analyzers.TypeScript.Metrics;

/// <summary>
/// Computes type-level coupling (efferent coupling, Ce) and cohesion (LCOM4) for a single TypeScript/JavaScript
/// class or interface declaration using tree-sitter syntax.
/// </summary>
public static class TsTypeMetrics
{
    private static readonly HashSet<string> BuiltInTypes = new(StringComparer.Ordinal)
    {
        "Array", "ReadonlyArray", "Promise", "Record", "Partial", "Required", "Readonly", "Pick", "Omit",
        "Exclude", "Extract", "NonNullable", "ReturnType", "Parameters", "InstanceType", "Awaited",
        "Set", "Map", "WeakMap", "WeakSet", "Date", "RegExp", "Error", "TypeError", "RangeError",
        "Function", "Object", "String", "Number", "Boolean", "Symbol", "BigInt", "Uint8Array", "ArrayBuffer",
        "console", "Math", "JSON", "Intl", "URL", "URLSearchParams", "Headers", "Request", "Response",
    };

    public sealed record Result(
        int EfferentCoupling,
        int Lcom4,
        int MethodCount,
        int FieldCount,
        IReadOnlySet<string> ReferencedKeys);

    /// <summary>Computes Ce and LCOM4 for a <c>class_declaration</c>, <c>abstract_class_declaration</c>, or <c>interface_declaration</c>.</summary>
    public static Result Analyze(TsNode typeNode, TsSyntaxTree tree, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(typeNode);
        ArgumentNullException.ThrowIfNull(tree);

        var typeName = typeNode.Field("name")?.Text ?? string.Empty;
        var typeParams = CollectTypeParameters(typeNode);
        var referenced = CollectReferencedTypes(typeNode, typeName, typeParams, tree, ct);
        var (lcom4, methodCount, fieldCount) = typeNode.Kind is "interface_declaration"
            ? (0, 0, 0)
            : ComputeLcom4(typeNode, ct);

        return new Result(referenced.Count, lcom4, methodCount, fieldCount, referenced);
    }

    private static HashSet<string> CollectTypeParameters(TsNode typeNode)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (typeNode.Field("type_parameters") is { } tp)
        {
            foreach (var param in tp.Descendants("type_parameter"))
            {
                if (param.Field("name")?.Text is { } n && !string.IsNullOrEmpty(n))
                {
                    names.Add(n);
                }
            }
        }

        return names;
    }

    private static HashSet<string> CollectReferencedTypes(
        TsNode typeNode,
        string selfName,
        HashSet<string> typeParams,
        TsSyntaxTree tree,
        CancellationToken ct)
    {
        var referenced = new HashSet<string>(StringComparer.Ordinal);

        foreach (var node in typeNode.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (ReferencedTypeName(node, tree) is not { } name || !IsExternalType(name, selfName, typeParams))
            {
                continue;
            }

            referenced.Add(tree.Imports.TryGetValue(name, out var imported)
                ? $"{imported.Module}:{imported.Name}"
                : name);
        }

        return referenced;
    }

    private static string? ReferencedTypeName(TsNode node, TsSyntaxTree tree) =>
        node.Kind switch
        {
            "type_identifier" => node.Text,
            "identifier" when tree.Imports.ContainsKey(node.Text)
                && !(node.Parent?.Kind == "member_expression" && Equals(node.Parent.Field("property"), node)) => node.Text,
            "new_expression" when node.Field("constructor") is { Kind: "identifier" } ctor => ctor.Text,
            _ => null,
        };

    private static bool IsExternalType(string name, string selfName, HashSet<string> typeParams) =>
        !string.IsNullOrEmpty(name)
        && !string.Equals(name, selfName, StringComparison.Ordinal)
        && !typeParams.Contains(name)
        && !BuiltInTypes.Contains(name);

    private static (int Lcom4, int MethodCount, int FieldCount) ComputeLcom4(TsNode classNode, CancellationToken ct)
    {
        var body = classNode.Field("body");
        if (body is null)
        {
            return (0, 0, 0);
        }

        var (fields, methods) = CollectClassMembers(body, ct);
        if (methods.Count == 0 || fields.Count == 0)
        {
            return (0, methods.Count, fields.Count);
        }

        if (methods.Count == 1)
        {
            return (1, 1, fields.Count);
        }

        var adj = BuildMethodAdjacency(methods, fields, ct);
        return (CountConnectedComponents(adj), methods.Count, fields.Count);
    }

    private static (HashSet<string> Fields, List<(string Name, TsNode Node)> Methods) CollectClassMembers(
        TsNode body,
        CancellationToken ct)
    {
        var fields = new HashSet<string>(StringComparer.Ordinal);
        var methods = new List<(string Name, TsNode Node)>();

        foreach (var member in body.NamedChildren)
        {
            ct.ThrowIfCancellationRequested();
            if (member.Kind is "public_field_definition" or "field_definition")
            {
                if (member.Field("name")?.Text is { Length: > 0 } fname)
                {
                    fields.Add(fname);
                }
            }
            else if (member.Kind == "method_definition")
            {
                var mname = member.Field("name")?.Text ?? string.Empty;
                if (string.Equals(mname, "constructor", StringComparison.Ordinal))
                {
                    // Parameter properties (e.g. constructor(private readonly svc: Svc)) count as fields.
                    CollectParameterProperties(member, fields);
                }
                else if (!string.IsNullOrEmpty(mname))
                {
                    methods.Add((mname, member));
                }
            }
        }

        return (fields, methods);
    }

    private static HashSet<int>[] BuildMethodAdjacency(
        List<(string Name, TsNode Node)> methods,
        HashSet<string> fields,
        CancellationToken ct)
    {
        var methodIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var adj = new HashSet<int>[methods.Count];
        for (var i = 0; i < methods.Count; i++)
        {
            methodIndex.TryAdd(methods[i].Name, i);
            adj[i] = [];
        }

        var fieldToMethods = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < methods.Count; i++)
        {
            RecordMemberEdges(methods[i].Node, i, fields, methodIndex, fieldToMethods, adj, ct);
        }

        ConnectSharedFieldMethods(fieldToMethods, adj);
        return adj;
    }

    private static void RecordMemberEdges(
        TsNode methodNode,
        int index,
        HashSet<string> fields,
        Dictionary<string, int> methodIndex,
        Dictionary<string, List<int>> fieldToMethods,
        HashSet<int>[] adj,
        CancellationToken ct)
    {
        foreach (var expr in methodNode.Descendants("member_expression"))
        {
            ct.ThrowIfCancellationRequested();
            if (expr.Field("object")?.Kind != "this" || expr.Field("property") is not { } prop)
            {
                continue;
            }

            var target = prop.Text;
            if (fields.Contains(target))
            {
                if (!fieldToMethods.TryGetValue(target, out var list))
                {
                    list = [];
                    fieldToMethods[target] = list;
                }
                list.Add(index);
            }
            else if (methodIndex.TryGetValue(target, out var other) && other != index)
            {
                adj[index].Add(other);
                adj[other].Add(index);
            }
        }
    }

    private static void ConnectSharedFieldMethods(
        Dictionary<string, List<int>> fieldToMethods,
        HashSet<int>[] adj)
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
            visited[i] = true;
            queue.Enqueue(i);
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

        return components;
    }

    private static void CollectParameterProperties(TsNode ctor, HashSet<string> fields)
    {
        var parameters = ctor.Field("parameters");
        if (parameters is null)
        {
            return;
        }

        foreach (var param in parameters.NamedChildren)
        {
            if (param.Kind is not ("required_parameter" or "optional_parameter"))
            {
                continue;
            }

            var hasModifier = param.NamedChildren.Any(c => c.Kind is "accessibility_modifier" or "override_modifier");
            if (!hasModifier)
            {
                continue;
            }

            if (param.Field("pattern")?.Text is { } name && !string.IsNullOrEmpty(name))
            {
                fields.Add(name);
            }
        }
    }
}
