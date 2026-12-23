using System.Runtime.CompilerServices;
using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>
/// What the rules ask about Java syntax: expressions, statements, members, annotations, and the types that declarations in
/// the same file give away (there are no others: ADR 0073).
/// </summary>
internal static class J
{
    private static readonly ConditionalWeakTable<JavaSyntaxTree, ILookup<string, Variable>> VariablesByName = [];
    private static readonly ConditionalWeakTable<JavaSyntaxTree, Dictionary<string, int>> NameCounts = [];

    /// <summary>A variable, parameter or field: where it is declared, its type and the part of the file that sees it.</summary>
    /// <param name="Name">The node with its name.</param>
    /// <param name="Declaration">The declaration statement, field, parameter or resource.</param>
    /// <param name="Type">Its type; null for lambda parameters without one, and for <c>var</c>.</param>
    /// <param name="Value">What it starts with.</param>
    /// <param name="Scope">The node that sees it.</param>
    internal sealed record Variable(JavaNode Name, JavaNode Declaration, JavaNode? Type, JavaNode? Value, JavaNode Scope)
    {
        public bool IsField => Declaration.Kind is "field_declaration" or "constant_declaration";

        public bool IsParameter => Declaration.Kind is "formal_parameter" or "spread_parameter" or "inferred_parameters" or "lambda_expression";
    }

    // Expressions

    public static IReadOnlyList<JavaNode> Args(JavaNode call) => JavaSyntaxTree.Arguments(call);

    /// <summary>One argument of a call; null when it has fewer.</summary>
    public static JavaNode? Arg(JavaNode call, int index) => Args(call) is var arguments && index >= 0 && index < arguments.Count ? arguments[index] : null;

    /// <summary>The name of the method that is called; empty for anything else.</summary>
    public static string Name(JavaNode call) => JavaSyntaxTree.MethodName(call) ?? string.Empty;

    public static JavaNode? Receiver(JavaNode call) => JavaSyntaxTree.Receiver(call);

    public static string? Op(JavaNode node) => node.Field("operator")?.Text;

    /// <summary>The expression inside parentheses (and the condition of an <c>if</c>, which has them).</summary>
    public static JavaNode Inner(JavaNode node)
    {
        while (node.Kind is "parenthesized_expression" or "condition" && node.NamedChildren.FirstOrDefault(c => !IsComment(c)) is { } inner)
        {
            node = inner;
        }

        return node;
    }

    public static bool IsComment(JavaNode node) => node.Kind is "line_comment" or "block_comment";

    /// <summary>The nearest ancestor that is not a parenthesis.</summary>
    public static JavaNode? Outer(JavaNode node)
    {
        var parent = node.Parent;
        while (parent?.Kind is "parenthesized_expression" or "condition")
        {
            parent = parent.Parent;
        }

        return parent;
    }

    public static bool Same(JavaNode? first, JavaNode? second) => first is not null && second is not null && Compact(first.Text) == Compact(second.Text);

    private static string Compact(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));

    /// <summary>Whether reading the expression twice gives the same: no calls, assignments or object creations.</summary>
    public static bool IsPure(JavaNode node) => !node.Descendants().Append(node).Any(n => n.Kind is "method_invocation" or "object_creation_expression" or "assignment_expression" or "update_expression" or "array_creation_expression");

    public static bool IsNull(JavaNode? node) => node is { Kind: "null_literal" };

    public static bool IsNumber(JavaNode? node) => node is { Kind: "decimal_integer_literal" or "hex_integer_literal" or "octal_integer_literal" or "binary_integer_literal" or "decimal_floating_point_literal" or "hex_floating_point_literal" };

    public static bool IsLiteral(JavaNode? node) => IsNumber(node) || node is { Kind: "string_literal" or "character_literal" or "true" or "false" or "null_literal" }
        || node is { Kind: "unary_expression" } && IsNumber(node.Field("operand"));

    /// <summary>The value of a whole number, also a negative one.</summary>
    public static long? Integer(JavaNode? node)
    {
        if (node is { Kind: "unary_expression" } && Op(node) == "-")
        {
            return -Integer(node.Field("operand"));
        }

        var text = node?.Text.Replace("_", string.Empty, StringComparison.Ordinal).TrimEnd('l', 'L') ?? string.Empty;
        return node?.Kind switch
        {
            "decimal_integer_literal" when long.TryParse(text, out var number) => number,
            "hex_integer_literal" when long.TryParse(text.AsSpan(2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var number) => number,
            _ => null,
        };
    }

    public static string? Text(JavaNode? node) => node is null ? null : JavaSyntaxTree.StringValue(node);

    /// <summary>Whether an assignment, <c>++</c> or <c>--</c> changes the variable that this identifier names.</summary>
    public static bool IsWritten(JavaNode name) => name.Parent switch
    {
        { Kind: "assignment_expression" } assignment => name.Equals(assignment.Field("left")),
        { Kind: "update_expression" } => true,
        { Kind: "field_access" } access when access.Field("object")?.Kind == "this" && name.Equals(access.Field("field")) => IsWritten(access),
        _ => false,
    };

    /// <summary>Whether it is a call of a static method: <c>Type.name(…)</c>, or <c>name(…)</c> with a static import.</summary>
    public static bool IsStaticCall(JavaNode call, string type, params ReadOnlySpan<string> names) => call.Kind == "method_invocation" && names.Contains(Name(call))
        && (Receiver(call) is { } receiver ? receiver.Kind is "identifier" or "field_access" or "scoped_identifier" && call.Tree.IsType(receiver, type) && VariableOf(receiver) is null : call.Tree.StaticImport(Name(call)) == $"{type}.{Name(call)}");

    /// <summary>Whether it creates an object of one of these types.</summary>
    public static bool IsNew(JavaNode? node, params ReadOnlySpan<string> types) => node is { Kind: "object_creation_expression" } && node.Tree.IsAnyType(node.Field("type"), types);

    // Types

    /// <summary>The variable, parameter or field an identifier (or <c>this.name</c>) refers to; the nearest when several share the name.</summary>
    public static Variable? VariableOf(JavaNode? expression)
    {
        if (expression is { Kind: "field_access" } access && access.Field("object")?.Kind == "this" && access.Field("field") is { } field)
        {
            return Find(field).FirstOrDefault(v => v.IsField);
        }

        return expression is { Kind: "identifier" } ? Find(expression).FirstOrDefault() : null;
    }

    private static IEnumerable<Variable> Find(JavaNode name) => Variables(name.Tree)[name.Text]
        .Where(v => v.Scope.StartIndex <= name.StartIndex && v.Scope.EndIndex >= name.EndIndex && (v.IsField || v.Name.StartIndex <= name.StartIndex))
        .OrderBy(v => v.Scope.EndIndex - v.Scope.StartIndex);

    /// <summary>All variables, parameters and fields of the file, by name.</summary>
    public static ILookup<string, Variable> Variables(JavaSyntaxTree tree) => VariablesByName.GetValue(tree, t => Declared(t).ToLookup(v => v.Name.Text, StringComparer.Ordinal));

    private static IEnumerable<Variable> Declared(JavaSyntaxTree tree) => [.. Declarators(tree), .. Named(tree), .. LambdaParameters(tree)];

    /// <summary>Fields and local variables.</summary>
    private static IEnumerable<Variable> Declarators(JavaSyntaxTree tree)
    {
        foreach (var node in tree.Nodes("local_variable_declaration", "field_declaration", "constant_declaration"))
        {
            foreach (var declarator in node.Fields("declarator"))
            {
                yield return new Variable(declarator.Field("name")!, node, DeclaredType(node, declarator), declarator.Field("value"), node.Parent!);
            }
        }
    }

    /// <summary>The written type, or for <c>var</c> the class of the new object; the declarator itself for <c>int a[]</c>.</summary>
    private static JavaNode? DeclaredType(JavaNode declaration, JavaNode declarator)
    {
        if (declarator.Field("dimensions") is not null)
        {
            return declarator;
        }

        var type = declaration.Field("type");
        if (type?.Text != "var")
        {
            return type;
        }

        return declarator.Field("value") is { Kind: "object_creation_expression" } made ? made.Field("type") : null;
    }

    private static JavaNode? NameOf(JavaNode node) => node.Field("name") ?? node.Kind switch
    {
        "spread_parameter" => node.NamedChildren.FirstOrDefault(c => c.Kind == "variable_declarator")?.Field("name"),
        "type_pattern" or "record_pattern_component" => node.NamedChildren.LastOrDefault(c => c.Kind == "identifier"),
        _ => null,
    };

    /// <summary>Parameters, resources, loop variables and patterns.</summary>
    private static IEnumerable<Variable> Named(JavaSyntaxTree tree)
    {
        foreach (var node in tree.Nodes("formal_parameter", "spread_parameter", "catch_formal_parameter", "resource", "enhanced_for_statement", "instanceof_expression", "type_pattern", "record_pattern_component"))
        {
            var name = NameOf(node);
            if (name is null)
            {
                continue;
            }

            var scope = node.Kind switch
            {
                "formal_parameter" or "spread_parameter" => node.Parent?.Parent,
                "catch_formal_parameter" => node.Parent,
                "resource" => node.Parent?.Parent,
                "enhanced_for_statement" => node,
                _ => node.Ancestors().FirstOrDefault(a => a.Kind is "block" or "switch_rule" or "lambda_expression" or "class_body"),
            };
            var type = node.Kind switch
            {
                "catch_formal_parameter" => node.NamedChildren.FirstOrDefault(c => c.Kind == "catch_type")?.NamedChildren.FirstOrDefault(),
                "instanceof_expression" => node.Field("right"),
                "spread_parameter" => node,
                "type_pattern" or "record_pattern_component" => node.NamedChildren.FirstOrDefault(),
                _ => node.Field("type"),
            };
            yield return new Variable(name, node, type?.Text == "var" ? null : type, node.Kind == "resource" ? node.Field("value") : null, scope ?? tree.Root);
        }
    }

    private static IEnumerable<Variable> LambdaParameters(JavaSyntaxTree tree)
    {
        foreach (var node in tree.Nodes("lambda_expression"))
        {
            foreach (var name in node.Field("parameters") switch
            {
                { Kind: "identifier" } only => [only],
                { Kind: "inferred_parameters" } several => several.NamedChildren.Where(c => c.Kind == "identifier"),
                _ => [],
            })
            {
                yield return new Variable(name, node, null, null, node);
            }
        }
    }

    /// <summary>The type of an expression as the file shows it: of a variable, <c>new</c>, a cast, or a method of the same class; null when it does not.</summary>
    public static JavaNode? TypeOf(JavaNode? expression)
    {
        if (expression is null)
        {
            return null;
        }

        expression = Inner(expression);
        return expression.Kind switch
        {
            "identifier" or "field_access" => VariableOf(expression)?.Type,
            "object_creation_expression" or "cast_expression" => expression.Field("type"),
            "array_creation_expression" => expression,
            "method_invocation" when Receiver(expression) is null or { Kind: "this" } && Methods(expression.Tree, Name(expression)) is [{ } only] => only.Field("type"),
            _ => null,
        };
    }

    /// <summary>Whether the file shows that the expression has one of these types.</summary>
    public static bool Is(JavaNode? expression, params ReadOnlySpan<string> types) => TypeOf(expression) is { } type && type.Kind is not ("array_type" or "variable_declarator" or "spread_parameter" or "array_creation_expression") && expression!.Tree.IsAnyType(type, types);

    public static bool IsArray(JavaNode? expression) => TypeOf(expression)?.Kind is "array_type" or "variable_declarator" or "spread_parameter" or "array_creation_expression";

    public static bool IsString(JavaNode? expression) => expression is not null && (Inner(expression) is var inner && inner.Kind == "string_literal" || Is(expression, "java.lang.String")
        || inner.Kind == "binary_expression" && Op(inner) == "+" && (IsString(inner.Field("left")) || IsString(inner.Field("right")))
        || inner.Kind == "method_invocation" && (IsStaticCall(inner, "java.lang.String", "valueOf", "format", "join") || Args(inner).Count == 0 && Name(inner) == "toString"
            || IsString(Receiver(inner)) && Name(inner) is "trim" or "strip" or "substring" or "toLowerCase" or "toUpperCase" or "replace" or "replaceAll" or "concat" or "repeat"));

    /// <summary>The primitive type of an expression, when a literal, cast or declaration shows it.</summary>
    public static string? Primitive(JavaNode? expression)
    {
        if (expression is null)
        {
            return null;
        }

        expression = Inner(expression);
        return expression.Kind switch
        {
            "decimal_integer_literal" or "hex_integer_literal" or "octal_integer_literal" or "binary_integer_literal" or "decimal_floating_point_literal" => PrimitiveOfNumber(expression),
            "true" or "false" => "boolean",
            "character_literal" => "char",
            "unary_expression" => Op(expression) == "!" ? "boolean" : Primitive(expression.Field("operand")),
            "binary_expression" when Op(expression) is "+" or "-" or "*" or "/" or "%" => PrimitiveOfCalculation(expression),
            _ => TypeOf(expression) is { Kind: "integral_type" or "floating_point_type" or "boolean_type" } type ? type.Text : null,
        };
    }

    private static string PrimitiveOfNumber(JavaNode literal)
    {
        if (literal.Kind == "decimal_floating_point_literal")
        {
            return literal.Text[^1] is 'f' or 'F' ? "float" : "double";
        }

        return literal.Text[^1] is 'l' or 'L' ? "long" : "int";
    }

    private static string? PrimitiveOfCalculation(JavaNode calculation) =>
        Primitive(calculation.Field("left")) is { } left && Primitive(calculation.Field("right")) is { } right ? Wider(left, right) : null;

    private static string? Wider(string left, string right)
    {
        if (left == "boolean" || right == "boolean")
        {
            return null;
        }

        if (left == "double" || right == "double")
        {
            return "double";
        }

        if (left == "float" || right == "float")
        {
            return "float";
        }

        return left == "long" || right == "long" ? "long" : "int";
    }

    public static bool IsBoxed(JavaNode? expression) => Is(expression, "java.lang.Integer", "java.lang.Long", "java.lang.Double", "java.lang.Float", "java.lang.Short", "java.lang.Byte", "java.lang.Character", "java.lang.Boolean");

    public static bool IsCollection(JavaNode? expression) => Is(expression, "java.util.Collection", "java.util.List", "java.util.ArrayList", "java.util.LinkedList", "java.util.Set", "java.util.HashSet", "java.util.LinkedHashSet", "java.util.TreeSet", "java.util.SortedSet", "java.util.Queue", "java.util.Deque", "java.util.ArrayDeque", "java.util.concurrent.CopyOnWriteArrayList");

    public static bool IsList(JavaNode? expression) => Is(expression, "java.util.List", "java.util.ArrayList", "java.util.LinkedList");

    public static bool IsMap(JavaNode? expression) => Is(expression, "java.util.Map", "java.util.HashMap", "java.util.LinkedHashMap", "java.util.TreeMap", "java.util.SortedMap", "java.util.concurrent.ConcurrentMap", "java.util.concurrent.ConcurrentHashMap");

    public static bool IsBuilder(JavaNode? expression) => Is(expression, "java.lang.StringBuilder", "java.lang.StringBuffer");

    /// <summary>The type's name without its package; empty for primitive types and none.</summary>
    public static string Simple(JavaNode? type) => type is null || JavaSyntaxTree.TypeName(type) is not { } name ? string.Empty : name[(name.LastIndexOf('.') + 1)..];

    /// <summary>The names that a field or method declares; none for other members.</summary>
    public static IEnumerable<string> MemberNames(JavaNode member) => member.Kind switch
    {
        "field_declaration" => member.Fields("declarator").Select(d => d.Field("name")!.Text),
        "method_declaration" => [member.Field("name")!.Text],
        _ => [],
    };

    // Statements

    /// <summary>The statements of a block; the statement itself when it is not one.</summary>
    public static List<JavaNode> Statements(JavaNode? body)
    {
        if (body is null)
        {
            return [];
        }

        return body.Kind is "block" or "constructor_body" or "switch_block_statement_group" ? [.. body.NamedChildren.Where(c => !IsComment(c) && c.Kind != "switch_label")] : [body];
    }

    /// <summary>The only statement of a block, or the statement itself.</summary>
    public static JavaNode? Only(JavaNode? body)
    {
        if (Statements(body) is [{ } only])
        {
            return only.Kind == "block" ? Only(only) : only;
        }

        return null;
    }

    /// <summary>The statement or member a number of places after (or before) this one in the same block.</summary>
    public static JavaNode? Sibling(JavaNode node, int offset)
    {
        if (node.Parent?.Kind is "if_statement" or "do_statement" || IsLoop(node.Parent))
        {
            return null;
        }

        var siblings = node.Parent?.NamedChildren.Where(c => !IsComment(c)).ToList() ?? [];
        var index = siblings.FindIndex(node.Equals) + offset;
        return index >= 0 && index < siblings.Count ? siblings[index] : null;
    }

    public static bool HasComment(JavaNode node) => node.Children.Any(IsComment);

    /// <summary>The expression that an expression statement is.</summary>
    public static JavaNode? Expression(JavaNode? statement) => statement is { Kind: "expression_statement" } ? statement.NamedChildren.FirstOrDefault(c => !IsComment(c)) : null;

    public static bool IsJump(JavaNode? node) => node?.Kind is "return_statement" or "throw_statement" or "break_statement" or "continue_statement" or "yield_statement";

    public static bool IsLoop(JavaNode? node) => node?.Kind is "for_statement" or "enhanced_for_statement" or "while_statement" or "do_statement";

    /// <summary>What belongs to the node itself: its descendants, but not those in lambdas and classes inside it.</summary>
    public static IEnumerable<JavaNode> Own(JavaNode node)
    {
        foreach (var child in node.NamedChildren)
        {
            yield return child;
            if (child.Kind is not ("lambda_expression" or "class_body" or "class_declaration" or "interface_declaration" or "enum_declaration" or "record_declaration"))
            {
                foreach (var descendant in Own(child))
                {
                    yield return descendant;
                }
            }
        }
    }

    /// <summary>The method, constructor or lambda holding the node.</summary>
    public static JavaNode? Function(JavaNode node) => node.Ancestors().FirstOrDefault(a => a.Kind is "method_declaration" or "constructor_declaration" or "compact_constructor_declaration" or "lambda_expression" or "static_initializer" || a.Kind == "class_body");

    /// <summary>The method or constructor holding the node, unless a class in between holds it.</summary>
    public static JavaNode? Method(JavaNode node) => node.Ancestors().TakeWhile(a => a.Kind is not ("class_body" or "enum_body_declarations" or "interface_body")).FirstOrDefault(a => a.Kind is "method_declaration" or "constructor_declaration" or "compact_constructor_declaration");

    // Members

    public static JavaNode? Modifiers(JavaNode declaration) => declaration.NamedChildren.FirstOrDefault(c => c.Kind == "modifiers");

    public static bool Has(JavaNode declaration, string modifier) => Modifiers(declaration)?.Children.Any(c => c.Kind == modifier) == true;

    public static IEnumerable<JavaNode> Annotations(JavaNode declaration) => Modifiers(declaration)?.NamedChildren.Where(c => c.Kind is "annotation" or "marker_annotation") ?? [];

    /// <summary>The first of these annotations (by simple name) on a declaration.</summary>
    public static JavaNode? Annotation(JavaNode? declaration, params string[] names) => declaration is null ? null
        : Annotations(declaration).FirstOrDefault(a => names.Contains(AnnotationName(a), StringComparer.Ordinal));

    public static string AnnotationName(JavaNode annotation) => annotation.Field("name") is { } name ? name.Text[(name.Text.LastIndexOf('.') + 1)..] : string.Empty;

    /// <summary>The value an annotation gives an element; <c>value</c> may also stand alone.</summary>
    public static JavaNode? Element(JavaNode? annotation, string name)
    {
        if (annotation?.Field("arguments") is { } arguments)
        {
            return arguments.NamedChildren.FirstOrDefault(c => c.Kind == "element_value_pair" && c.Field("key")?.Text == name)?.Field("value")
                ?? (name == "value" ? arguments.NamedChildren.FirstOrDefault(c => c.Kind != "element_value_pair" && !IsComment(c)) : null);
        }

        return null;
    }

    /// <summary>The parameters of a method, constructor or record.</summary>
    public static List<JavaNode> Parameters(JavaNode function) => [.. function.Field("parameters")?.NamedChildren.Where(c => c.Kind is "formal_parameter" or "spread_parameter" or "identifier") ?? []];

    public static string ParameterName(JavaNode parameter) => parameter.Kind == "identifier" ? parameter.Text
        : (parameter.Field("name") ?? parameter.NamedChildren.FirstOrDefault(c => c.Kind == "variable_declarator")?.Field("name"))?.Text ?? string.Empty;

    /// <summary>The class, interface, enum, record or anonymous class whose member the node is.</summary>
    public static JavaNode? Owner(JavaNode member) => member.Parent is { Kind: "enum_body_declarations" } declarations ? declarations.Parent?.Parent : member.Parent?.Parent;

    /// <summary>The members of a class, interface, enum or record.</summary>
    public static IEnumerable<JavaNode> Members(JavaNode? type) => (type?.Field("body") ?? type?.NamedChildren.FirstOrDefault(c => c.Kind == "class_body"))?.NamedChildren
        .SelectMany(c => c.Kind == "enum_body_declarations" ? c.NamedChildren : [c]).Where(c => !IsComment(c)) ?? [];

    public static JavaNode? MethodNamed(JavaNode? type, string name, int parameters = -1) => Members(type).FirstOrDefault(m => m.Kind == "method_declaration" && m.Field("name")?.Text == name && (parameters < 0 || Parameters(m).Count == parameters));

    /// <summary>All methods of the file with this name.</summary>
    public static List<JavaNode> Methods(JavaSyntaxTree tree, string name) => [.. tree.Nodes("method_declaration").Where(m => m.Field("name")?.Text == name)];

    /// <summary>The type a class extends.</summary>
    public static JavaNode? Superclass(JavaNode? type) => type?.Field("superclass")?.NamedChildren.FirstOrDefault();

    /// <summary>The interfaces a class implements, or an interface extends.</summary>
    public static IEnumerable<JavaNode> Interfaces(JavaNode? type) => type?.NamedChildren.FirstOrDefault(c => c.Kind is "super_interfaces" or "extends_interfaces")?.NamedChildren.SelectMany(c => c.Kind is "type_list" or "interface_type_list" ? c.NamedChildren : [c]) ?? [];

    public static bool Implements(JavaNode? type, string qualifiedName) => Interfaces(type).Any(i => i.Tree.IsType(i, qualifiedName));

    /// <summary>The types a method says it throws.</summary>
    public static IEnumerable<JavaNode> Thrown(JavaNode method) => method.NamedChildren.FirstOrDefault(c => c.Kind == "throws")?.NamedChildren ?? [];

    /// <summary>The types a catch clause takes.</summary>
    public static IEnumerable<JavaNode> Caught(JavaNode clause) => clause.NamedChildren.FirstOrDefault(c => c.Kind == "catch_formal_parameter")?.NamedChildren.FirstOrDefault(c => c.Kind == "catch_type")?.NamedChildren ?? [];

    /// <summary>How often a name is written in the file.</summary>
    public static int Count(JavaSyntaxTree tree, string name) => NameCounts.GetValue(tree, t => t.Nodes("identifier", "type_identifier")
        .GroupBy(n => n.Text, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal)).GetValueOrDefault(name);

    // Tests

    public static bool IsTest(JavaNode? method) => Annotation(method, "Test", "ParameterizedTest", "RepeatedTest", "TestFactory", "TestTemplate") is not null;

    public static bool IsInTest(JavaNode node) => node.Ancestors().Any(a => a.Kind == "method_declaration" && IsTest(a));

    /// <summary>Whether the file has tests.</summary>
    public static bool HasTests(JavaSyntaxTree tree) => tree.Nodes("method_declaration").Any(IsTest);

    /// <summary>Whether it is a call of a JUnit or TestNG assertion with one of these names.</summary>
    public static bool IsAssertion(JavaNode call, params ReadOnlySpan<string> names) => call.Kind == "method_invocation" && names.Contains(Name(call))
        && (Receiver(call) is not { } receiver || receiver.Text is "Assert" or "Assertions" or "TestCase");

    /// <summary>The <c>assertThat(…)</c> a chain of calls starts from.</summary>
    public static JavaNode? AssertThat(JavaNode call)
    {
        JavaNode? node = call;
        while (node is { Kind: "method_invocation" } && Name(node) != "assertThat")
        {
            node = Receiver(node);
        }

        return node is { Kind: "method_invocation" } ? node : null;
    }

    // Other

    /// <summary>The names in a chain of calls, from the last: <c>a.b().c()</c> gives c, b.</summary>
    public static IEnumerable<JavaNode> Chain(JavaNode call)
    {
        for (JavaNode? node = call; node is { Kind: "method_invocation" }; node = Receiver(node))
        {
            yield return node;
        }
    }
}
