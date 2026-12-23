using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Rules.TypeScript;

/// <summary>What the start of a URL built at run time tells about where it points.</summary>
internal static class Urls
{
    /// <summary>
    /// The constant text a string starts with: <c>/orders/</c> for <c>`/orders/${id}`</c> or <c>'/orders/' + id</c>;
    /// null when it starts with a value.
    /// </summary>
    public static string? ConstantPrefix(TsNode expression, int depth = 0)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        if (depth > 4)
        {
            return null;
        }

        return expression.Kind switch
        {
            "string" => TsSyntaxTree.StringValue(expression),
            "template_string" => string.Concat(expression.NamedChildren.TakeWhile(c => c.Kind != "template_substitution").Select(c => c.Text)),
            "binary_expression" when StringFlow.Operator(expression) == "+" && expression.Field("left") is { } left => ConstantPrefix(left, depth + 1),
            "identifier" when StringFlow.Values(expression) is [var only] => ConstantPrefix(only, depth + 1),
            _ => null,
        };
    }

    /// <summary>
    /// Whether a prefix fixes the target: a path with more than its leading slash (<c>"/" + next</c> can become
    /// <c>//evil.example</c>), or a scheme and host followed by a slash.
    /// </summary>
    public static bool FixesTarget(string? prefix)
    {
        if (prefix is null)
        {
            return false;
        }

        if (prefix.Length >= 2 && prefix[0] == '/' && prefix[1] is not ('/' or '\\'))
        {
            return true;
        }

        foreach (var scheme in (ReadOnlySpan<string>)["https://", "http://"])
        {
            if (prefix.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return prefix[scheme.Length..].IndexOf('/', StringComparison.Ordinal) >= 1; // after a host of at least one character
            }
        }

        return false;
    }

    /// <summary>
    /// A check on the URL's variable (<c>startsWith</c>, an allowlist's <c>includes</c> or <c>has</c>), or a test of any
    /// URL's <c>host</c>, <c>hostname</c> or <c>origin</c>, in the function before <paramref name="call"/>.
    /// </summary>
    public static bool IsChecked(TsNode call, TsNode url)
    {
        if (Calls.EnclosingFunction(call) is not { } function)
        {
            return false;
        }

        var variable = TsSyntaxTree.Unwrap(url) is { Kind: "identifier" } id ? id.Text : null;
        return function.Descendants().Any(n => n.StartLine <= call.StartLine && n switch
        {
            { Kind: "call_expression" } check => Calls.CalleeName(check) is "startsWith" or "includes" or "has" or "test" or "isLocalUrl" or "isSafeUrl" or "isAllowed"
                && (variable is null || check.Text.Contains(variable, StringComparison.Ordinal)) && !check.Equals(call),
            { Kind: "member_expression" } member => member.Field("property")?.Text is "host" or "hostname" or "origin"
                && member.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).Any(a => a.Kind is "if_statement" or "binary_expression" or "ternary_expression"),
            _ => false,
        });
    }
}
