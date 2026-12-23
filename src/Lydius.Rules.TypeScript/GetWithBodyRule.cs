using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>fetch</c> and <c>new Request</c> with <c>body</c> and no method, or <c>GET</c> or <c>HEAD</c>: they throw.
/// </summary>
[LydiusRule(
    "typescript/get-with-body",
    FindingKind.Sast,
    "GET request with a body",
    Severity.High,
    "fetch and new Request with body and no method, or GET or HEAD: they throw.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7733",
    Group = "Reliability")]
public sealed class GetWithBodyRule() : TypeScriptNodeRule("call_expression", "new_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Callee(node) is "fetch" or "Request" or "window.fetch" or "globalThis.fetch" && Ts.Args(node) is [_, { Kind: "object" } options] && !options.NamedChildren.Any(c => c.Kind is "spread_element") && Ts.Option(options, "body") is { Kind: not ("undefined" or "null") } body
            && (Ts.Option(options, "method") is { } method ? TsSyntaxTree.StringValue(method)?.ToUpperInvariant() is "GET" or "HEAD" : !options.NamedChildren.Any(c => c.Kind == "shorthand_property_identifier" && c.Text == "method")))
        {
            return At(body, "GET and HEAD requests cannot have a body, so this throws. Set the method, or put it in the URL.");
        }

        return null;
    }
}
