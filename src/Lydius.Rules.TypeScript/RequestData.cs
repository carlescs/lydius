using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Whether a value comes from an HTTP request: <c>req.params</c>, <c>req.query</c>, <c>req.body</c>, headers and
/// cookies of Express-style handlers (<c>req</c>, <c>request</c>, Koa's <c>ctx</c> and <c>ctx.request</c>), directly,
/// through local variables (also destructured ones), templates, <c>+</c> and path-joining calls. Other calls hide the
/// origin: they may validate the value (<c>path.basename</c> strips directories).
/// </summary>
internal static partial class RequestData
{
    private const int MaxDepth = 4;

    /// <summary>Calls that pass a value through unchanged enough to keep its origin.</summary>
    private static readonly HashSet<string> PassThrough = new(StringComparer.Ordinal)
    {
        "join", "resolve", "normalize", "concat", "toString", "trim", "toLowerCase", "toUpperCase", "decodeURIComponent", "decodeURI", "String",
    };

    public static bool Contains(TsNode expression, int depth = 0)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return false;
        }

        return expression.Kind switch
        {
            "member_expression" or "subscript_expression" => RequestMember().IsMatch(expression.Text),
            "identifier" or "shorthand_property_identifier" => StringFlow.Values(expression).Any(v => Contains(v, depth + 1)) || Destructured(expression, depth),
            "template_string" => expression.NamedChildren.Where(c => c.Kind == "template_substitution").SelectMany(c => c.NamedChildren).Any(v => Contains(v, depth + 1)),
            "binary_expression" => expression.NamedChildren.Any(side => Contains(side, depth + 1)),
            "ternary_expression" => new[] { expression.Field("consequence"), expression.Field("alternative") }.OfType<TsNode>().Any(b => Contains(b, depth + 1)),
            "augmented_assignment_expression" => expression.Field("right") is { } right && Contains(right, depth + 1),
            "call_expression" => PassesThrough(expression, depth),
            _ => false,
        };
    }

    private static bool PassesThrough(TsNode call, int depth) =>
        Calls.CalleeName(call) is { } name && PassThrough.Contains(name)
            && (StringFlow.Arguments(call).Any(a => Contains(a, depth + 1)) || Calls.Receiver(call) is { } receiver && Contains(receiver, depth + 1));

    /// <summary><c>const { file } = req.params</c> and <c>const { name: file } = req.query</c>.</summary>
    private static bool Destructured(TsNode identifier, int depth)
    {
        var scope = Calls.EnclosingFunction(identifier) ?? identifier.Ancestors().LastOrDefault();
        return scope is not null && scope.Descendants("variable_declarator").Any(d =>
            d.Field("name") is { Kind: "object_pattern" } pattern && Binds(pattern, identifier.Text)
                && d.Field("value") is { } value && Contains(value, depth + 1));
    }

    private static bool Binds(TsNode pattern, string name) => pattern.NamedChildren.Any(p => p.Kind switch
    {
        "shorthand_property_identifier_pattern" => p.Text == name,
        "pair_pattern" => p.Field("value") is { Kind: "identifier" } local && local.Text == name,
        "object_assignment_pattern" => p.Field("left")?.Text == name,
        _ => false,
    });

    [GeneratedRegex(@"^(req|request|ctx|ctx\s*\.\s*request)\s*\.\s*(params|query|body|headers|cookies)\b")]
    private static partial Regex RequestMember();
}
