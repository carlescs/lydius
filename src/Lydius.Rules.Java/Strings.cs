using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>
/// Whether a string is built at run time: concatenated (<c>+</c>, <c>+=</c>, <c>concat</c>), formatted
/// (<c>String.format</c>, <c>formatted</c>, <c>String.join</c>) or appended (<c>StringBuilder</c>) from a value that is
/// not a constant, followed through local variables and fields. Constants are literals and names in capitals
/// (<c>TABLE_NAME</c>).
/// </summary>
internal static class Strings
{
    private const int MaxDepth = 5;

    /// <summary>How the string is built ("concatenation", "String.format"…), or null when it is a constant or unknown.</summary>
    public static string? HowBuilt(JavaNode expression) => HowBuilt(expression, 0);

    /// <summary>Whether the value is a compile-time constant (a literal or a constant's name), or built only from those.</summary>
    public static bool IsConstant(JavaNode expression)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        return expression.Kind switch
        {
            "string_literal" => JavaSyntaxTree.StringValue(expression) is not null,
            "decimal_integer_literal" or "hex_integer_literal" or "decimal_floating_point_literal" or "character_literal" or "true" or "false" or "null_literal" => true,
            "identifier" => Code.IsConstantName(expression.Text),
            "field_access" => expression.Field("field") is { } field && Code.IsConstantName(field.Text),
            "binary_expression" => expression.Field("left") is { } left && expression.Field("right") is { } right && IsConstant(left) && IsConstant(right),
            _ => false,
        };
    }

    /// <summary>The constant parts of a string expression, through local variables and builders.</summary>
    public static List<string> Fragments(JavaNode expression)
    {
        var text = new List<string>();
        Fragments(expression, 0, text);
        return text;
    }

    private static string? HowBuilt(JavaNode expression, int depth)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return null;
        }

        switch (expression.Kind)
        {
            case "binary_expression" when expression.Children.Any(c => c.Kind == "+"):
                return IsConstant(expression) ? null : "concatenation";

            case "assignment_expression" when expression.Field("right") is { } right:
                return IsConstant(right) ? null : "concatenation";

            case "ternary_expression":
                return expression.Fields("consequence").Concat(expression.Fields("alternative"))
                    .Select(branch => HowBuilt(branch, depth + 1)).FirstOrDefault(how => how is not null);

            case "identifier":
                return Code.Values(expression).Select(value => HowBuilt(value, depth + 1)).FirstOrDefault(how => how is not null);

            case "method_invocation":
                return HowCalled(expression, depth);

            default:
                return null;
        }
    }

    private static string? HowCalled(JavaNode call, int depth)
    {
        var method = JavaSyntaxTree.MethodName(call);
        var receiver = JavaSyntaxTree.Receiver(call);
        var arguments = JavaSyntaxTree.Arguments(call);
        switch (method)
        {
            case "format" or "join" or "valueOf" when receiver is { Text: "String" }:
                return StringMethod(method, arguments);

            case "formatted" when receiver is not null:
                return AnyBuilt(arguments) ? "formatted" : null;

            case "concat" when receiver is not null:
                return AnyBuilt(arguments) || HowBuilt(receiver, depth + 1) is not null ? "concat" : null;

            case "toString" when receiver is not null && Builder(receiver) is { } builder:
                return AnyBuilt(Appends(builder, receiver)) ? "a StringBuilder" : null;

            // sb.append(…).append(…).toString() and chained appends on new StringBuilder(…).
            case "append" when receiver is not null:
                return AnyBuilt(arguments) ? "a StringBuilder" : HowBuilt(receiver, depth + 1);

            default:
                return null;
        }
    }

    /// <summary><c>String.format</c>, <c>join</c> or <c>valueOf</c> given a value built at run time (the format itself does not count).</summary>
    private static string? StringMethod(string method, IReadOnlyList<JavaNode> arguments)
    {
        var values = method == "format" ? arguments.Skip(1) : arguments;
        return AnyBuilt(values) ? $"String.{method}" : null;
    }

    private static bool AnyBuilt(IEnumerable<JavaNode> values) => values.Any(value => !IsConstant(value));

    /// <summary>The <c>StringBuilder</c>/<c>StringBuffer</c> local a <c>toString()</c> is called on, as its identifier.</summary>
    private static JavaNode? Builder(JavaNode receiver)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        if (receiver.Kind != "identifier")
        {
            return null;
        }

        var type = Code.DeclaredType(receiver);
        return type is not null && (type.Tree.IsType(type, "java.lang.StringBuilder") || type.Tree.IsType(type, "java.lang.StringBuffer")
            || type.Text == "var" && Code.Values(receiver).Any(v => v is { Kind: "object_creation_expression" } c
                && (c.Tree.IsType(c.Field("type"), "java.lang.StringBuilder") || c.Tree.IsType(c.Field("type"), "java.lang.StringBuffer"))))
            ? receiver
            : null;
    }

    /// <summary>What is appended to a builder in its method: the arguments of <c>name.append(…)</c> chains and of its constructor.</summary>
    private static IEnumerable<JavaNode> Appends(JavaNode builder, JavaNode use)
    {
        if (Code.EnclosingMethod(use) is not { } scope)
        {
            yield break;
        }

        foreach (var value in Code.Values(builder))
        {
            foreach (var argument in JavaSyntaxTree.Arguments(JavaSyntaxTree.Unwrap(value)))
            {
                yield return argument;
            }
        }

        foreach (var call in scope.Descendants("method_invocation"))
        {
            if (JavaSyntaxTree.MethodName(call) is "append" or "insert" && Root(call)?.Text == builder.Text)
            {
                foreach (var argument in JavaSyntaxTree.Arguments(call))
                {
                    yield return argument;
                }
            }
        }
    }

    /// <summary>The expression a call chain starts from: <c>sb</c> in <c>sb.append(a).append(b)</c>.</summary>
    private static JavaNode? Root(JavaNode call)
    {
        var current = JavaSyntaxTree.Receiver(call);
        while (current is { Kind: "method_invocation" })
        {
            current = JavaSyntaxTree.Receiver(current);
        }

        return current is { Kind: "identifier" } ? current : null;
    }

    private static void Fragments(JavaNode expression, int depth, List<string> text)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return;
        }

        switch (expression.Kind)
        {
            case "string_literal":
                text.Add(JavaSyntaxTree.StringValue(expression) ?? string.Empty);
                break;

            case "identifier":
                var builder = Builder(expression);
                var values = builder is null ? Code.Values(expression) : Code.Values(expression).Concat(Appends(builder, expression));
                foreach (var value in values)
                {
                    Fragments(value, depth + 1, text);
                }

                break;

            case "assignment_expression" when expression.Field("right") is { } right:
                Fragments(right, depth + 1, text);
                break;

            case "binary_expression" or "ternary_expression" or "method_invocation" or "argument_list" or "object_creation_expression":
                foreach (var child in expression.NamedChildren)
                {
                    Fragments(child, depth + 1, text);
                }

                break;
        }
    }
}
