using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>Names of calls and functions, read from the syntax alone.</summary>
internal static class Calls
{
    /// <summary>The name a call is made by: <c>f</c> for <c>f(…)</c>, <c>query</c> for <c>db.query(…)</c>.</summary>
    public static string? CalleeName(TsNode call) => (call.Field("function") ?? call.Field("constructor")) is { } callee
        ? TsSyntaxTree.Unwrap(callee) switch
        {
            { Kind: "identifier" } name => name.Text,
            { Kind: "member_expression" } member => member.Field("property")?.Text,
            _ => null,
        }
        : null;

    /// <summary>The object a method is called on: <c>db</c> for <c>db.query(…)</c>.</summary>
    public static TsNode? Receiver(TsNode call) =>
        call.Field("function") is { } callee && TsSyntaxTree.Unwrap(callee) is { Kind: "member_expression" } member ? member.Field("object") : null;

    /// <summary>The innermost function around a node, or null at the top level.</summary>
    public static TsNode? EnclosingFunction(TsNode node) => node.Ancestors().FirstOrDefault(IsFunction);

    /// <summary>
    /// A function's name: its own, or the variable, property or field it is assigned to
    /// (<c>const merge = (a, b) => …</c>, <c>{ merge(a, b) { … } }</c>).
    /// </summary>
    public static string? FunctionName(TsNode function)
    {
        if (function.Field("name") is { } name)
        {
            return Name(name);
        }

        return function.Parent switch
        {
            { Kind: "variable_declarator" } declarator => declarator.Field("name") is { Kind: "identifier" } variable ? variable.Text : null,
            { Kind: "pair" } pair => pair.Field("key") is { } key ? Name(key) : null,
            { Kind: "assignment_expression" } assignment => assignment.Field("left") is { } left ? Name(left) : null,
            { Kind: "public_field_definition" or "field_definition" } field => (field.Field("name") ?? field.Field("property")) is { } f ? Name(f) : null,
            _ => null,
        };
    }

    /// <summary>The name a target or key gives: <c>x</c>, <c>this.x</c>, <c>o.x</c>, <c>'x'</c>.</summary>
    public static string? Name(TsNode node)
    {
        node = TsSyntaxTree.Unwrap(node);
        return node.Kind switch
        {
            "identifier" or "property_identifier" or "private_property_identifier" or "shorthand_property_identifier" or "type_identifier" => node.Text.TrimStart('#'),
            "member_expression" => node.Field("property")?.Text.TrimStart('#'),
            "string" => TsSyntaxTree.StringValue(node),
            _ => null,
        };
    }

    public static bool IsFunction(TsNode node) => node.Kind is "function_declaration" or "function_expression" or "function"
        or "arrow_function" or "method_definition" or "generator_function_declaration" or "generator_function";
}
