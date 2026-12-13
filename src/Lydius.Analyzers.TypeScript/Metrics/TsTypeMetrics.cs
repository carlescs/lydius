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

        void TryAddLocalOrImport(string name)
        {
            if (string.IsNullOrEmpty(name)
                || string.Equals(name, selfName, StringComparison.Ordinal)
                || typeParams.Contains(name)
                || BuiltInTypes.Contains(name))
            {
                return;
            }

            if (tree.Imports.TryGetValue(name, out var imported))
            {
                referenced.Add($"{imported.Module}:{imported.Name}");
            }
            else
            {
                referenced.Add(name);
            }
        }

        foreach (var node in typeNode.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            switch (node.Kind)
            {
                case "type_identifier":
                    TryAddLocalOrImport(node.Text);
                    break;
                case "identifier" when tree.Imports.ContainsKey(node.Text):
                    // Skip property names in member expressions (obj.prop)
                    if (node.Parent?.Kind == "member_expression" && Equals(node.Parent.Field("property"), node))
                    {
                        break;
                    }
                    TryAddLocalOrImport(node.Text);
                    break;
                case "new_expression":
                    if (node.Field("constructor") is { Kind: "identifier" } ctor)
                    {
                        TryAddLocalOrImport(ctor.Text);
                    }
                    break;
            }
        }

        return referenced;
    }

    private static (int Lcom4, int MethodCount, int FieldCount) ComputeLcom4(TsNode classNode, CancellationToken ct)
    {
        var body = classNode.Field("body");
        if (body is null)
        {
            return (0, 0, 0);
        }

        var fields = new HashSet<string>(StringComparer.Ordinal);
        var methods = new List<(string Name, TsNode Node)>();

        foreach (var member in body.NamedChildren)
        {
            ct.ThrowIfCancellationRequested();
            switch (member.Kind)
            {
                case "public_field_definition":
                case "field_definition":
                    if (member.Field("name")?.Text is { } fname && !string.IsNullOrEmpty(fname))
                    {
                        fields.Add(fname);
                    }
                    break;

                case "method_definition":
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
                    break;
            }
        }

        if (methods.Count == 0 || fields.Count == 0)
        {
            return (0, methods.Count, fields.Count);
        }

        if (methods.Count == 1)
        {
            return (1, 1, fields.Count);
        }

        var methodIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < methods.Count; i++)
        {
            methodIndex.TryAdd(methods[i].Name, i);
        }

        var adj = new HashSet<int>[methods.Count];
        for (var i = 0; i < methods.Count; i++)
        {
            adj[i] = [];
        }

        var fieldToMethods = new Dictionary<string, List<int>>(StringComparer.Ordinal);

        for (var i = 0; i < methods.Count; i++)
        {
            foreach (var expr in methods[i].Node.Descendants("member_expression"))
            {
                ct.ThrowIfCancellationRequested();
                var obj = expr.Field("object");
                var prop = expr.Field("property");
                if (obj?.Kind != "this" || prop is null)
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
                    list.Add(i);
                }
                else if (methodIndex.TryGetValue(target, out var j) && j != i)
                {
                    adj[i].Add(j);
                    adj[j].Add(i);
                }
            }
        }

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

        var visited = new bool[methods.Count];
        var components = 0;
        var queue = new Queue<int>();

        for (var i = 0; i < methods.Count; i++)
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

        return (components, methods.Count, fields.Count);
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
