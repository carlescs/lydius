using System.Globalization;
using System.Runtime.CompilerServices;
using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>
/// What the rules ask about Go syntax: calls, literals, statements, functions, and the values and types that declarations in
/// the same file give away (there are no others: ADR 0088).
/// </summary>
internal static class G
{
    private static readonly ConditionalWeakTable<GoSyntaxTree, ILookup<string, Variable>> VariablesByName = [];

    /// <summary>A place where a variable gets a value or a type.</summary>
    /// <param name="Name">The identifier that is declared or assigned.</param>
    /// <param name="Statement">The declaration, assignment or parameter.</param>
    /// <param name="Type">The written type; null when there is none.</param>
    /// <param name="Value">What it gets; for several results of one call, the call.</param>
    /// <param name="Scope">The function that holds it; null for variables and constants of the package.</param>
    internal sealed record Variable(GoNode Name, GoNode Statement, GoNode? Type, GoNode? Value, GoNode? Scope);

    // Expressions

    public static IReadOnlyList<GoNode> Args(GoNode? call) => call?.Kind switch
    {
        "call_expression" => [.. call.Field("arguments")?.NamedChildren.Where(a => a.Kind != "comment") ?? []],
        "type_conversion_expression" => call.Field("operand") is { } operand ? [operand] : [],
        _ => [],
    };

    /// <summary>One argument of a call; null when it has fewer.</summary>
    public static GoNode? Arg(GoNode? call, int index) => Args(call) is var arguments && index >= 0 && index < arguments.Count ? arguments[index] : null;

    /// <summary>The name of the function or method that is called; empty for anything else.</summary>
    public static string Name(GoNode? call) => call is { Kind: "call_expression" } && call.Field("function") is { } function
        ? (function.Kind switch { "selector_expression" => function.Field("field")?.Text, "identifier" => function.Text, _ => null }) ?? string.Empty
        : string.Empty;

    /// <summary>What a method is called on (<c>db</c> in <c>db.Query(sql)</c>), or the package of a function.</summary>
    public static GoNode? Receiver(GoNode? call) => call is { Kind: "call_expression" } && call.Field("function") is { Kind: "selector_expression" } function ? function.Field("operand") : null;

    /// <summary>The function of an imported package that is called, e.g. <c>crypto/md5.New</c>; null for anything else.</summary>
    public static string? Called(GoNode? call) => call is { Kind: "call_expression" } ? call.Tree.Resolve(call.Field("function")) : null;

    public static bool Calls(GoNode? call, params ReadOnlySpan<string> functions) => Called(call) is { } called && functions.Contains(called);

    public static string? Op(GoNode node) => node.Field("operator")?.Text;

    /// <summary>The expression inside parentheses.</summary>
    public static GoNode Inner(GoNode node)
    {
        while (node.Kind == "parenthesized_expression" && node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is { } inner)
        {
            node = inner;
        }

        return node;
    }

    /// <summary>The expression inside parentheses, <c>&amp;x</c>, <c>[]byte(x)</c> and <c>string(x)</c>.</summary>
    public static GoNode Unwrap(GoNode node)
    {
        while (true)
        {
            var inner = node.Kind switch
            {
                "parenthesized_expression" => node.NamedChildren.FirstOrDefault(c => c.Kind != "comment"),
                "unary_expression" when Op(node) is "&" or "*" => node.Field("operand"),
                "type_conversion_expression" when node.Field("type")?.Text is "[]byte" or "[]rune" => node.Field("operand"),
                "call_expression" when node.Field("function")?.Text == "string" => Arg(node, 0),
                _ => null,
            };
            if (inner is null)
            {
                return node;
            }

            node = inner;
        }
    }

    /// <summary>Whether two pieces of code are the same but for spaces, line breaks and comments.</summary>
    public static bool Same(GoNode? first, GoNode? second) => first is not null && second is not null && (first.Text == second.Text || first.Kind == second.Kind && Tokens(first) == Tokens(second));

    /// <summary>The tokens of the code, without comments, semicolons and line breaks. Text in strings stays as it is.</summary>
    public static string Tokens(GoNode node)
    {
        var tokens = new System.Text.StringBuilder();
        AddTokens(node, tokens);
        return tokens.ToString();
    }

    private static void AddTokens(GoNode node, System.Text.StringBuilder tokens)
    {
        if (node.Kind == "comment")
        {
            return;
        }

        var hasChildren = false;
        if (node.Kind is not ("interpreted_string_literal" or "raw_string_literal"))
        {
            foreach (var child in node.Children)
            {
                hasChildren = true;
                AddTokens(child, tokens);
            }
        }

        if (!hasChildren && node.Text.AsSpan().Trim() is not ("" or ";") and var text)
        {
            tokens.Append(text).Append('\n');
        }
    }

    /// <summary>Whether reading the expression twice gives the same: no calls and no receiving from channels.</summary>
    public static bool IsPure(GoNode node) => !node.Descendants().Append(node).Any(n => n.Kind is "call_expression" or "func_literal" || n.Kind == "unary_expression" && Op(n) == "<-");

    public static bool IsNumber(GoNode? node) => node is { Kind: "int_literal" or "float_literal" or "imaginary_literal" };

    public static bool IsLiteral(GoNode? node) => IsNumber(node) || node is { Kind: "interpreted_string_literal" or "raw_string_literal" or "rune_literal" or "true" or "false" or "nil" or "iota" }
        || node is { Kind: "unary_expression" } && IsNumber(node.Field("operand"));

    /// <summary>The value of a whole number, also of a constant of this file, a shift (<c>1 &lt;&lt; 14</c>) or a conversion (<c>os.FileMode(0o777)</c>).</summary>
    public static long? Integer(GoNode? node, int depth = 0)
    {
        if (node is null || depth > 4)
        {
            return null;
        }

        node = Inner(node);
        return node.Kind switch
        {
            "int_literal" => ParseInteger(node.Text),
            "identifier" => Constant(node) is { } value ? Integer(value, depth + 1) : null,
            "unary_expression" when Op(node) == "-" => -Integer(node.Field("operand"), depth + 1),
            "binary_expression" => Calculate(Op(node), Integer(node.Field("left"), depth + 1), Integer(node.Field("right"), depth + 1)),
            "call_expression" when node.Tree.Resolve(node.Field("function")) is "os.FileMode" or "io/fs.FileMode" => Integer(Arg(node, 0), depth + 1),
            _ => null,
        };
    }

    private static long? Calculate(string? operation, long? left, long? right) => operation switch
    {
        "<<" when right is >= 0 and < 63 => left << (int)right,
        "*" => left * right,
        "+" => left + right,
        "|" => left | right,
        _ => null,
    };

    private static long? ParseInteger(string text)
    {
        text = text.Replace("_", string.Empty, StringComparison.Ordinal);
        try
        {
            return text switch
            {
                _ when text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) => Convert.ToInt64(text[2..], 16),
                _ when text.StartsWith("0b", StringComparison.OrdinalIgnoreCase) => Convert.ToInt64(text[2..], 2),
                _ when text.StartsWith("0o", StringComparison.OrdinalIgnoreCase) => Convert.ToInt64(text[2..], 8),
                _ when text.Length > 1 && text[0] == '0' => Convert.ToInt64(text[1..], 8),
                _ => long.Parse(text, CultureInfo.InvariantCulture),
            };
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The string of a literal, or of a variable or constant that only ever is that literal.</summary>
    public static string? Text(GoNode? node)
    {
        if (node is null)
        {
            return null;
        }

        return GoSyntaxTree.StringValue(node) ?? (Inner(node) is { Kind: "identifier" } name ? GoSyntaxTree.StringValue(Constant(name)) : null);
    }

    /// <summary>The only value a variable or constant ever gets; null when it has several, none that the file shows, or is a parameter.</summary>
    public static GoNode? Constant(GoNode name) => VariablesOf(name) is [{ Value: { } value } only] && Declares(only) ? value : null;

    private static bool Declares(Variable variable) => variable.Statement.Kind is "short_var_declaration" or "var_spec" or "const_spec";

    // Variables

    /// <summary>The declarations and assignments of the variable that an identifier names: those of its function, else those of the package.</summary>
    public static List<Variable> VariablesOf(GoNode? name)
    {
        if (name is not { Kind: "identifier" })
        {
            return [];
        }

        var all = VariablesByName.GetValue(name.Tree, t => ReadVariables(t).ToLookup(v => v.Name.Text, StringComparer.Ordinal))[name.Text];
        var local = all.Where(v => v.Scope is { } scope && scope.StartIndex <= name.StartIndex && scope.EndIndex >= name.EndIndex).ToList();
        return local.Exists(IsDeclaration) ? local : [.. all.Where(v => v.Scope is null || v.Statement.Kind == "assignment_statement")];
    }

    private static bool IsDeclaration(Variable variable) => variable.Statement.Kind != "assignment_statement";

    /// <summary>The values that a variable gets in its function, or that a variable of the package gets.</summary>
    public static IEnumerable<GoNode> Values(GoNode? name) => VariablesOf(name).Select(v => v.Value).OfType<GoNode>();

    public static bool IsParameter(GoNode? name) => VariablesOf(name).Exists(v => v.Statement.Kind is "parameter_declaration" or "variadic_parameter_declaration");

    private static List<Variable> ReadVariables(GoSyntaxTree tree)
    {
        var variables = new List<Variable>();
        foreach (var node in tree.Nodes("short_var_declaration", "assignment_statement"))
        {
            AddPairs(node, null, Items(node.Field("left")), Items(node.Field("right")), variables);
        }

        foreach (var node in tree.Nodes("var_spec", "const_spec"))
        {
            AddPairs(node, node.Field("type"), [.. node.Fields("name").Where(n => n.Kind == "identifier")], Items(node.Field("value")), variables);
        }

        foreach (var node in tree.Nodes("range_clause"))
        {
            AddPairs(node, null, Items(node.Field("left")), node.Field("right") is { } right ? [right] : [], variables);
        }

        foreach (var node in tree.Nodes("parameter_declaration", "variadic_parameter_declaration"))
        {
            variables.AddRange(node.Fields("name").Where(n => n.Kind == "identifier").Select(n => new Variable(n, node, node.Field("type"), null, node.Parent?.Parent)));
        }

        return variables;
    }

    private static void AddPairs(GoNode statement, GoNode? type, List<GoNode> names, List<GoNode> values, List<Variable> variables)
    {
        var scope = Function(statement);
        for (var i = 0; i < names.Count; i++)
        {
            if (names[i].Kind == "identifier")
            {
                variables.Add(new Variable(names[i], statement, type, values.Count == names.Count ? values[i] : values.FirstOrDefault(), scope));
            }
        }
    }

    /// <summary>The expressions of a list; the node itself when it is not one.</summary>
    public static List<GoNode> Items(GoNode? list)
    {
        if (list is null)
        {
            return [];
        }

        return list.Kind == "expression_list" ? [.. list.NamedChildren.Where(c => c.Kind != "comment")] : [list];
    }

    /// <summary>
    /// The type of an expression as the file shows it, with the import path of its package and without <c>*</c>
    /// (<c>net/http.Request</c>): of a parameter, a variable with a type, <c>T{…}</c>, <c>&amp;T{…}</c> or <c>new(T)</c>. Null when it does not.
    /// </summary>
    public static string? TypeOf(GoNode? expression)
    {
        if (expression is null)
        {
            return null;
        }

        expression = Inner(expression);
        return expression.Kind switch
        {
            "identifier" => VariablesOf(expression).Select(v => v.Type is { } type ? TypeName(type) : TypeOfValue(v.Value)).FirstOrDefault(t => t is not null),
            _ => TypeOfValue(expression),
        };
    }

    private static string? TypeOfValue(GoNode? value) => value?.Kind switch
    {
        "unary_expression" when Op(value) == "&" => TypeOfValue(value.Field("operand")),
        "composite_literal" => value.Field("type") is { } type ? TypeName(type) : null,
        "call_expression" when Name(value) == "new" && Arg(value, 0) is { } type => TypeName(type),
        _ => null,
    };

    public static string TypeName(GoNode type)
    {
        while (type.Kind == "pointer_type" && type.NamedChildren.FirstOrDefault() is { } inner)
        {
            type = inner;
        }

        return type.Tree.Resolve(type) ?? type.Text;
    }

    /// <summary>The value that a composite literal gives a field; null when it does not.</summary>
    public static GoNode? FieldValue(GoNode literal, string name) => Keyed(literal).FirstOrDefault(k => k.Key.Text == name).Value;

    /// <summary>The <c>key: value</c> pairs of a composite literal.</summary>
    public static IEnumerable<(GoNode Key, GoNode Value)> Keyed(GoNode literal) => (literal.Field("body")?.NamedChildren ?? [])
        .Where(c => c.Kind == "keyed_element").Select(c => c.NamedChildren.Where(e => e.Kind != "comment").ToList())
        .Where(pair => pair.Count == 2).Select(pair => (Element(pair[0]), Element(pair[1])));

    private static GoNode Element(GoNode node) => node.Kind == "literal_element" && node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is { } inner ? inner : node;

    /// <summary>
    /// What a field of an imported struct type is set to, wherever the file does it: <c>tls.Config{MinVersion: x}</c>, or
    /// <c>config.MinVersion = x</c> when the file shows the variable's type. A field name that no other type has
    /// (<paramref name="isUnique"/>) needs no type.
    /// </summary>
    public static GoNode? AssignedField(GoNode node, string type, string field, bool isUnique = false)
    {
        if (node.Kind == "composite_literal")
        {
            return node.Tree.Resolve(node.Field("type")) == type ? FieldValue(node, field) : null;
        }

        return node.Kind == "assignment_statement" && Items(node.Field("left")) is [{ Kind: "selector_expression" } target] && target.Field("field")?.Text == field && Op(node) is null or "="
            && (isUnique || TypeOf(target.Field("operand")) == type) ? Items(node.Field("right")).FirstOrDefault() : null;
    }

    // Statements

    /// <summary>The statements of a block or a case.</summary>
    public static List<GoNode> Statements(GoNode? body) =>
        [.. (body?.NamedChildren.FirstOrDefault(c => c.Kind == "statement_list")?.NamedChildren ?? []).Where(c => c.Kind is not ("comment" or "empty_statement"))];

    /// <summary>The call that a statement only is.</summary>
    public static GoNode? CallOf(GoNode? statement) => statement is { Kind: "expression_statement" } && statement.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call ? call : null;

    public static bool HasComment(GoNode node) => node.Descendants("comment").Any();

    public static bool IsElseIf(GoNode node) => node.Kind == "if_statement" && node.Parent is { Kind: "if_statement" } parent && node.Equals(parent.Field("alternative"));

    public static bool IsSwitch(GoNode node) => node.Kind is "expression_switch_statement" or "type_switch_statement" or "select_statement";

    public static bool IsCase(GoNode node) => node.Kind is "expression_case" or "type_case" or "communication_case" or "default_case";

    public static bool IsFunction(GoNode node) => node.Kind is "function_declaration" or "method_declaration" or "func_literal";

    /// <summary>The nearest function, method or function literal holding the node; null for declarations of the package.</summary>
    public static GoNode? Function(GoNode node) => node.Ancestors().FirstOrDefault(IsFunction);

    /// <summary>The declared function or method holding the node, through function literals.</summary>
    public static GoNode? Declaration(GoNode node) => node.Ancestors().FirstOrDefault(a => a.Kind is "function_declaration" or "method_declaration");

    /// <summary>What belongs to the node itself: its descendants, but not those in function literals inside it.</summary>
    public static IEnumerable<GoNode> Own(GoNode node)
    {
        foreach (var child in node.NamedChildren)
        {
            yield return child;
            if (child.Kind != "func_literal")
            {
                foreach (var descendant in Own(child))
                {
                    yield return descendant;
                }
            }
        }
    }

    /// <summary>The parameters of a function, by name; those without one are left out.</summary>
    public static IEnumerable<(GoNode Name, GoNode? Type)> Parameters(GoNode function) => (function.Field("parameters")?.NamedChildren ?? [])
        .Where(p => p.Kind is "parameter_declaration" or "variadic_parameter_declaration").SelectMany(p => p.Fields("name").Where(n => n.Kind == "identifier").Select(n => (n, p.Field("type"))));

    /// <summary>The other places in <paramref name="scope"/> with the variable's name.</summary>
    public static IEnumerable<GoNode> Uses(GoNode scope, GoNode name) => scope.Descendants("identifier").Where(i => i.Text == name.Text && !i.Equals(name));

    /// <summary>
    /// Whether a variable leaves its function: returned, given to a call, stored, sent or put in a literal. What happens to
    /// it later is not in sight, so rules about things to close or cancel leave it alone.
    /// </summary>
    public static bool Escapes(GoNode use)
    {
        var node = use;
        while (node.Parent is { Kind: "parenthesized_expression" or "expression_list" or "literal_element" or "keyed_element" or "literal_value" or "unary_expression" } parent)
        {
            node = parent;
        }

        return node.Parent switch
        {
            { Kind: "return_statement" or "argument_list" or "composite_literal" or "send_statement" or "var_spec" } => true,
            { Kind: "short_var_declaration" or "assignment_statement" } assignment => node.Equals(assignment.Field("right")),
            _ => false,
        };
    }

    /// <summary>Whether this is the package of a program, not of a library.</summary>
    public static bool IsMain(GoSyntaxTree tree) => tree.Package == "main";
}
