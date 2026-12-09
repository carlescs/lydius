using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Whether a string is assembled at run time from values that are not constants: a template string with
/// substitutions, <c>+</c> with a string, <c>concat</c>/<c>join</c>, or a variable given any of these in the same
/// function. As in the C# rules, parameters, properties and call results on their own are not "built": their origin
/// is unknown, and flagging them would be noise. Without types, <c>a + b</c> counts only when one side is a string.
/// </summary>
internal static class StringFlow
{
    private const int MaxDepth = 4;

    /// <returns>How the string is built ("a template string", …), or null when it is not built from runtime values.</returns>
    public static string? HowBuilt(TsNode expression, int depth = 0)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth || IsConstant(expression, depth))
        {
            return null;
        }

        return expression.Kind switch
        {
            "template_string" when !IsConstant(expression, depth) => "a template string",
            "binary_expression" when Operator(expression) == "+" => Concatenation(expression, depth),
            "ternary_expression" => Branches(expression).Select(b => HowBuilt(b, depth + 1)).FirstOrDefault(h => h is not null),
            "call_expression" when IsBuiltByConcatOrJoin(expression, depth) => "string concatenation",
            "identifier" => Values(expression).Select(v => HowBuilt(v, depth + 1)).FirstOrDefault(h => h is not null),

            // x += value
            "augmented_assignment_expression" when Operator(expression) == "+=" && expression.Field("right") is { } added
                => HowBuilt(added, depth + 1) ?? (IsConstant(added, depth + 1) ? null : "string concatenation"),
            _ => null,
        };
    }

    /// <summary>A value fixed in the code: a literal, a template without runtime substitutions, or a variable that only ever holds one.</summary>
    public static bool IsConstant(TsNode expression, int depth = 0)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        return expression.Kind switch
        {
            "string" or "number" or "true" or "false" or "null" or "undefined" or "regex" => true,
            "template_string" when !Substitutions(expression).Any() => true,
            _ when depth >= MaxDepth => false,
            "template_string" => Substitutions(expression).All(v => IsConstant(v, depth + 1)),
            "binary_expression" => expression.NamedChildren.Where(c => c.Kind != "comment").All(side => IsConstant(side, depth + 1)),
            "identifier" => Values(expression) is { Count: > 0 } values && IsConst(expression) && values.All(v => IsConstant(v, depth + 1)),
            _ => false,
        };
    }

    /// <summary>The values substituted into a template string.</summary>
    private static IEnumerable<TsNode> Substitutions(TsNode template) =>
        template.NamedChildren.Where(c => c.Kind == "template_substitution").SelectMany(c => c.NamedChildren);

    /// <summary>The two results of <c>c ? a : b</c>.</summary>
    private static IEnumerable<TsNode> Branches(TsNode ternary) =>
        new[] { ternary.Field("consequence"), ternary.Field("alternative") }.OfType<TsNode>();

    /// <summary><c>a + b</c>: built when a side is built, or when a side is a string and the other is not a constant.</summary>
    private static string? Concatenation(TsNode expression, int depth)
    {
        if (expression.Field("left") is not { } left || expression.Field("right") is not { } right)
        {
            return null;
        }

        if ((HowBuilt(left, depth + 1) ?? HowBuilt(right, depth + 1)) is { } how)
        {
            return how;
        }

        var stringy = IsStringy(left, depth + 1) || IsStringy(right, depth + 1);
        return stringy && (!IsConstant(left, depth + 1) || !IsConstant(right, depth + 1)) ? "string concatenation" : null;
    }

    /// <summary><c>'a'.concat(x)</c> and <c>[a, b].join(' ')</c> with a value that is not a constant.</summary>
    private static bool IsBuiltByConcatOrJoin(TsNode call, int depth)
    {
        if (call.Field("function") is not { Kind: "member_expression" } callee
            || callee.Field("property")?.Text is not ("concat" or "join")
            || callee.Field("object") is not { } target)
        {
            return false;
        }

        var isArray = target.Kind == "array";
        if (!isArray && !IsStringy(target, depth + 1))
        {
            return false;
        }

        return Arguments(call).Any(a => !IsConstant(a, depth + 1)) || isArray && target.NamedChildren.Any(e => !IsConstant(e, depth + 1));
    }

    /// <summary>The arguments of a call or <c>new</c> expression, spread arguments included.</summary>
    public static IReadOnlyList<TsNode> Arguments(TsNode call) =>
        call.Field("arguments") is { Kind: "arguments" } list ? [.. list.NamedChildren.Where(a => a.Kind != "comment")] : [];

    /// <summary>
    /// The values a variable is given: its initializer and later assignments, in the innermost enclosing function (or
    /// the file) that declares it. An augmented assignment (<c>x += …</c>) is returned whole.
    /// </summary>
    public static IReadOnlyList<TsNode> Values(TsNode identifier)
    {
        var name = identifier.Text;
        foreach (var scope in identifier.Ancestors().Where(IsScope))
        {
            var (declared, values) = ValuesIn(scope, name);

            // A parameter of this function: its value comes from the caller.
            if (declared || IsParameter(scope, name))
            {
                return values;
            }
        }

        return [];
    }

    /// <summary>Whether <paramref name="scope"/> declares the variable, and the values it is given there.</summary>
    private static (bool Declared, List<TsNode> Values) ValuesIn(TsNode scope, string name)
    {
        var values = new List<TsNode>();
        var declared = false;
        foreach (var node in scope.Descendants())
        {
            switch (node.Kind)
            {
                case "variable_declarator" when node.Field("name") is { Kind: "identifier" } declarator && declarator.Text == name:
                    declared = true;
                    if (node.Field("value") is { } value)
                    {
                        values.Add(value);
                    }

                    break;
                case "assignment_expression" or "augmented_assignment_expression"
                    when node.Field("left") is { Kind: "identifier" } target && target.Text == name && node.Field("right") is { } assigned:
                    values.Add(node.Kind == "augmented_assignment_expression" ? node : assigned);
                    break;
            }
        }

        return (declared, values);
    }

    /// <summary>Whether a name is a parameter of the innermost function that declares it: its value comes from the caller.</summary>
    public static bool IsParameter(TsNode identifier)
    {
        var name = identifier.Text;
        foreach (var scope in identifier.Ancestors().Where(IsScope))
        {
            if (IsParameter(scope, name))
            {
                return true;
            }

            if (scope.Descendants("variable_declarator").Any(d => d.Field("name") is { Kind: "identifier" } n && n.Text == name))
            {
                return false;
            }
        }

        return false;
    }

    private static bool IsParameter(TsNode scope, string name) =>
        scope.Field("parameters") is { } parameters
            && parameters.Descendants().Any(p => p.Kind is "identifier" && p.Text == name && p.Parent?.Kind is "required_parameter" or "optional_parameter" or "formal_parameters" or "assignment_pattern")
        || scope.Field("parameter") is { Kind: "identifier" } single && single.Text == name;

    /// <summary>The operator token of a binary or assignment expression.</summary>
    public static string? Operator(TsNode expression) => expression.Field("operator")?.Text;

    private static bool IsStringy(TsNode expression, int depth)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        return expression.Kind is "string" or "template_string"
            || expression.Kind == "binary_expression" && depth < MaxDepth && Operator(expression) == "+"
                && (expression.Field("left") is { } l && IsStringy(l, depth + 1) || expression.Field("right") is { } r && IsStringy(r, depth + 1));
    }

    /// <summary>Declared with <c>const</c>, or never assigned again: a later assignment could change it.</summary>
    private static bool IsConst(TsNode identifier) =>
        !Values(identifier).Any(v => v.Kind == "augmented_assignment_expression" || v.Parent?.Kind == "assignment_expression");

    private static bool IsScope(TsNode node) => node.Kind is "function_declaration" or "function_expression" or "function"
        or "arrow_function" or "method_definition" or "generator_function_declaration" or "program" or "class_static_block";
}
