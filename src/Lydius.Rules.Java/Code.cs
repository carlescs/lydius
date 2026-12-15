using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>Where code sits: its method, its type, the locals it can see.</summary>
internal static class Code
{
    /// <summary>The method or constructor holding the node, through lambdas and local classes' bodies.</summary>
    public static JavaNode? EnclosingMethod(JavaNode node) =>
        node.Ancestors().FirstOrDefault(a => a.Kind is "method_declaration" or "constructor_declaration" or "compact_constructor_declaration");

    /// <summary>The class, interface, enum or record holding the node.</summary>
    public static JavaNode? EnclosingType(JavaNode node) =>
        node.Ancestors().FirstOrDefault(a => a.Kind is "class_declaration" or "enum_declaration" or "record_declaration" or "interface_declaration" or "object_creation_expression");

    /// <summary>
    /// The values given to a local variable or parameter named like <paramref name="identifier"/>: its initializer and
    /// what is assigned to it (<c>=</c>, <c>+=</c>) in the same method, and for a field, in the same type.
    /// </summary>
    public static IEnumerable<JavaNode> Values(JavaNode identifier)
    {
        var name = identifier.Text;
        var scope = (JavaNode?)EnclosingMethod(identifier) ?? EnclosingType(identifier);
        if (scope is null)
        {
            yield break;
        }

        var declared = false;
        foreach (var node in scope.Descendants())
        {
            switch (node.Kind)
            {
                case "variable_declarator" when node.Field("name")?.Text == name:
                    declared = true;
                    if (node.Field("value") is { } value)
                    {
                        yield return value;
                    }

                    break;

                case "assignment_expression" when node.Field("left") is { } left && AssignedName(left) == name && node.Field("right") is { } right:
                    yield return node.Children.Any(c => c.Kind == "+=") ? node : right;
                    break;
            }
        }

        if (!declared && EnclosingType(identifier) is { } type && type != scope)
        {
            foreach (var field in type.Descendants("field_declaration"))
            {
                foreach (var declarator in field.Fields("declarator"))
                {
                    if (declarator.Field("name")?.Text == name && declarator.Field("value") is { } value)
                    {
                        yield return value;
                    }
                }
            }
        }
    }

    /// <summary>The declared type of a local variable, parameter or field named like <paramref name="identifier"/>, as seen from it.</summary>
    public static JavaNode? DeclaredType(JavaNode identifier)
    {
        var name = identifier.Text;
        foreach (var scope in new[] { EnclosingMethod(identifier), EnclosingType(identifier) })
        {
            if (scope is null)
            {
                continue;
            }

            foreach (var node in scope.Descendants())
            {
                switch (node.Kind)
                {
                    case "local_variable_declaration" or "field_declaration" when node.Fields("declarator").Any(d => d.Field("name")?.Text == name):
                        return node.Field("type");
                    case "formal_parameter" or "catch_formal_parameter" when node.Field("name")?.Text == name:
                        return node.Field("type");
                }
            }
        }

        return null;
    }

    /// <summary>The name an assignment writes: <c>x</c> in <c>x = …</c> and in <c>this.x = …</c>.</summary>
    public static string? AssignedName(JavaNode left) => left.Kind switch
    {
        "identifier" => left.Text,
        "field_access" => left.Field("field")?.Text,
        _ => null,
    };

    /// <summary>Whether the name looks like a constant (<c>MAX_SIZE</c>): all capitals, digits and underscores.</summary>
    public static bool IsConstantName(string name) =>
        name.Length > 0 && char.IsUpper(name[0]) && name.All(c => char.IsUpper(c) || char.IsDigit(c) || c == '_');
}
