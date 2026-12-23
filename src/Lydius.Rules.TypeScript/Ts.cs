using System.Runtime.CompilerServices;
using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>Small questions about TypeScript and JavaScript nodes that several rules ask.</summary>
internal static class Ts
{
    private static readonly ConditionalWeakTable<TsSyntaxTree, Dictionary<string, int>> NameCounts = [];
    private static readonly ConditionalWeakTable<TsSyntaxTree, ILookup<string, TsNode>> Declarations = [];

    private static readonly HashSet<string> TestFunctions = new(StringComparer.Ordinal) { "it", "test", "specify", "fit", "xit", "xtest" };

    private static readonly HashSet<string> SuiteFunctions = new(StringComparer.Ordinal) { "describe", "suite", "context", "fdescribe", "xdescribe" };

    private static readonly HashSet<string> Hooks = new(StringComparer.Ordinal) { "beforeEach", "afterEach", "beforeAll", "afterAll", "before", "after" };

    /// <summary>The arguments of a call or <c>new</c>, without comments.</summary>
    public static List<TsNode> Args(TsNode call) =>
        call.Field("arguments") is { Kind: "arguments" } arguments ? [.. arguments.NamedChildren.Where(a => a.Kind != "comment")] : [];

    /// <summary>The operator of a binary, unary, update or compound assignment expression.</summary>
    public static string? Op(TsNode node) => node.Field("operator")?.Text;

    /// <summary>The expression inside parentheses.</summary>
    public static TsNode Inner(TsNode node)
    {
        while (node.Kind == "parenthesized_expression" && node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is { } inner)
        {
            node = inner;
        }

        return node;
    }

    /// <summary>The callee as written, e.g. <c>Object.keys</c>.</summary>
    public static string Callee(TsNode call) => (call.Field("function") ?? call.Field("constructor"))?.Text ?? string.Empty;

    /// <summary>Whether two expressions are written the same.</summary>
    public static bool Same(TsNode? a, TsNode? b) => a is not null && b is not null && a.Kind == b.Kind && a.Text == b.Text;

    /// <summary>Whether evaluating an expression twice gives the same value and changes nothing, as far as syntax tells.</summary>
    public static bool IsPure(TsNode node) => !HasEffect(node) && !node.Descendants().Any(HasEffect);

    public static bool HasEffect(TsNode node) => node.Kind is "call_expression" or "new_expression" or "await_expression" or "yield_expression"
        or "assignment_expression" or "augmented_assignment_expression" or "update_expression";

    public static bool IsNullish(TsNode node) => node.Kind is "null" or "undefined" || node is { Kind: "identifier", Text: "undefined" };

    public static bool IsLiteral(TsNode node) => node.Kind is "string" or "number" or "true" or "false" or "null" or "undefined" or "regex"
        || node.Kind == "template_string" && TsSyntaxTree.StringValue(node) is not null;

    /// <summary>The statements of a block, a switch case or the file, without comments.</summary>
    public static List<TsNode> Statements(TsNode block) => block.Kind switch
    {
        "statement_block" or "program" => [.. block.NamedChildren.Where(c => c.Kind is not ("comment" or "hash_bang_line"))],
        "switch_case" or "switch_default" => [.. block.Fields("body").Where(c => c.Kind != "comment" && c.IsNamed)],
        "empty_statement" => [],
        _ => [block],
    };

    /// <summary>The only statement of a body, with or without braces.</summary>
    public static TsNode? Only(TsNode? body) => body is not null && Statements(body) is [var only] ? only : null;

    /// <summary>The statement after or before this one in the same block.</summary>
    public static TsNode? Sibling(TsNode statement, int offset)
    {
        if (statement.Parent is not { } parent)
        {
            return null;
        }

        var all = parent.Kind is "statement_block" or "program" or "switch_case" or "switch_default" ? Statements(parent) : [];
        var index = all.IndexOf(statement);
        return index < 0 ? null : all.ElementAtOrDefault(index + offset);
    }

    public static bool IsJump(TsNode node) => node.Kind is "return_statement" or "throw_statement" or "break_statement" or "continue_statement";

    /// <summary>The nodes below one, without entering functions and classes declared in it.</summary>
    public static IEnumerable<TsNode> Own(TsNode node)
    {
        foreach (var child in node.NamedChildren)
        {
            yield return child;
            if (!Calls.IsFunction(child) && child.Kind is not ("class_declaration" or "class"))
            {
                foreach (var below in Own(child))
                {
                    yield return below;
                }
            }
        }
    }

    /// <summary>The value of a property of an object literal.</summary>
    public static TsNode? Option(TsNode? options, string name)
    {
        if (options is null)
        {
            return null;
        }

        return TsSyntaxTree.Unwrap(options) is { Kind: "object" } literal
        ? literal.NamedChildren.FirstOrDefault(p => p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) == name)?.Field("value")
        : null;
    }

    /// <summary>How often a name is written in the file, as a variable or type.</summary>
    public static int Count(TsSyntaxTree tree, string name) => NameCounts.GetValue(tree, t => t
        .Nodes("identifier", "type_identifier", "shorthand_property_identifier", "shorthand_property_identifier_pattern", "private_property_identifier")
        .GroupBy(n => n.Text, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal)).GetValueOrDefault(name);

    /// <summary>The variables and functions declared with this name, anywhere in the file.</summary>
    public static List<TsNode> Declared(TsSyntaxTree tree, string name) => [.. Declarations.GetValue(tree, t => t
        .Nodes("function_declaration", "variable_declarator").ToLookup(d => d.Field("name")?.Text ?? string.Empty, StringComparer.Ordinal))[name]];

    /// <summary>Whether an identifier is the target of an assignment, <c>++</c> or <c>--</c>.</summary>
    public static bool IsWritten(TsNode name) => name.Parent switch
    {
        { Kind: "assignment_expression" or "augmented_assignment_expression" } assignment => name.Equals(assignment.Field("left")),
        { Kind: "update_expression" } => true,
        { Kind: "for_in_statement" } loop => name.Equals(loop.Field("left")),
        { Kind: "array_pattern" or "object_pattern" or "rest_pattern" or "pair_pattern" } => true,
        _ => false,
    };

    /// <summary>The body and parameters a function has.</summary>
    public static List<TsNode> Parameters(TsNode function) => function.Field("parameter") is { } single
        ? [single]
        : [.. (function.Field("parameters")?.NamedChildren ?? []).Where(p => p.Kind != "comment")];

    /// <summary>The name of a parameter that is a plain identifier.</summary>
    public static string? ParameterName(TsNode parameter) => parameter.Kind switch
    {
        "identifier" => parameter.Text,
        "required_parameter" or "optional_parameter" => parameter.Field("pattern") is { Kind: "identifier" } name ? name.Text : null,
        "assignment_pattern" => parameter.Field("left") is { Kind: "identifier" } name ? name.Text : null,
        _ => null,
    };

    public static bool IsAsync(TsNode function) => function.Children.Any(c => c.Kind == "async");

    /// <summary>The first name of a callee: <c>it</c> for <c>it.only.each(…)(…)</c>.</summary>
    public static string? Root(TsNode call)
    {
        var node = call;
        while (true)
        {
            var next = node.Kind switch
            {
                "call_expression" => node.Field("function"),
                "member_expression" => node.Field("object"),
                _ => null,
            };
            if (next is null)
            {
                return node.Kind == "identifier" ? node.Text : null;
            }

            node = next;
        }
    }

    /// <summary>A test: <c>it('…', () => …)</c>, also with <c>.only</c>, <c>.skip</c> or <c>.each</c>.</summary>
    public static bool IsTest(TsNode call) => Declares(call, TestFunctions);

    public static bool IsSuite(TsNode call) => Declares(call, SuiteFunctions);

    public static bool IsHook(TsNode call) => call.Kind == "call_expression" && call.Field("function") is { Kind: "identifier" } name && Hooks.Contains(name.Text)
        && Args(call).Exists(Calls.IsFunction);

    /// <summary>The function a test, suite or hook runs.</summary>
    public static TsNode? Callback(TsNode call) => Args(call).FirstOrDefault(Calls.IsFunction);

    /// <summary>Whether a node is in a test, a suite or a hook.</summary>
    public static bool IsInTest(TsNode node) => node.Ancestors().Any(a => a.Kind == "call_expression" && (IsTest(a) || IsSuite(a) || IsHook(a)));

    /// <summary>Whether the file declares tests.</summary>
    public static bool HasTests(TsSyntaxTree tree) => tree.Nodes("call_expression").Any(c => IsTest(c) || IsSuite(c));

    /// <summary>The <c>expect(…)</c> call a matcher chain starts with.</summary>
    public static TsNode? Expectation(TsNode node)
    {
        while (true)
        {
            var next = node.Kind switch
            {
                "call_expression" when node.Field("function") is { Kind: "identifier", Text: "expect" } => null,
                "call_expression" => node.Field("function"),
                "member_expression" => node.Field("object"),
                _ => null,
            };
            if (next is null)
            {
                return node.Kind == "call_expression" ? node : null;
            }

            node = next;
        }
    }

    /// <summary>The value of a class's <c>@Name({ … })</c> argument; null when the class has no such decorator.</summary>
    public static TsNode? Decorator(TsNode type, string name) =>
        type.NamedChildren.Concat(type.Parent is { Kind: "export_statement" } export ? export.NamedChildren : [])
            .Where(c => c.Kind == "decorator").FirstOrDefault(d => d.NamedChildren.FirstOrDefault() is { } call
                && (call.Kind == "call_expression" ? Calls.CalleeName(call) : call.Text) == name);

    /// <summary>Whether decorators stand before a class member (they are its siblings in the class body).</summary>
    public static bool IsDecorated(TsNode member) => member.NamedChildren.Any(c => c.Kind == "decorator")
        || member.Parent?.NamedChildren.TakeWhile(c => !c.Equals(member)).LastOrDefault(c => c.Kind != "comment")?.Kind == "decorator";

    /// <summary>The argument of a decorator call.</summary>
    public static TsNode? DecoratorArgument(TsNode? decorator) =>
        decorator?.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call ? Args(call).FirstOrDefault() : null;

    private static bool Declares(TsNode call, HashSet<string> names) => call.Kind == "call_expression" && Args(call) is [var title, _, ..] and var args
        && !Calls.IsFunction(title) && args.Exists(Calls.IsFunction) && Root(call) is { } root && names.Contains(root);
}
