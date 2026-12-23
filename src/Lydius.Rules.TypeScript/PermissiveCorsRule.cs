using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Access-Control-Allow-Origin: *</c>, <c>cors()</c> without options, <c>origin: '*'</c> or <c>origin: true</c>.
/// </summary>
[LydiusRule(
    "typescript/permissive-cors",
    FindingKind.Sast,
    "CORS open to any origin",
    Severity.Medium,
    "Access-Control-Allow-Origin: *, cors() without options, origin: '*' or origin: true.",
    HelpUri = "https://developer.mozilla.org/docs/Web/HTTP/CORS",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PermissiveCorsRule() : TypeScriptNodeRule("call_expression", "pair")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "pair")
        {
            return node.Field("key") is { } key && node.Field("value") is { } value && IsOpen(node, Calls.Name(key), value) ? At(node, Message) : null;
        }

        if (Calls.CalleeName(node) is "setHeader" or "header" or "set" or "append" or "writeHead" && Ts.Args(node) is [var header, var origin] && TsSyntaxTree.StringValue(header)?.Equals("Access-Control-Allow-Origin", StringComparison.OrdinalIgnoreCase) == true && TsSyntaxTree.StringValue(origin) == "*")
        {
            return At(node, Message);
        }

        return node.Field("function") is { Kind: "identifier" } callee && node.Tree.Resolve(callee) is { Module: "cors" } && Ts.Args(node).Count == 0 ? At(node, Message) : null;
    }

    private const string Message = "Any site can read the answers. Name the origins that may.";

    private static bool IsOpen(TsNode pair, string? name, TsNode value)
    {
        var isAny = TsSyntaxTree.StringValue(value) == "*";
        if (name == "origin")
        {
            return (isAny || value.Kind == "true") && pair.Ancestors().Any(a => a.Kind == "call_expression" && Calls.CalleeName(a) is "cors" or "enableCors" || a.Kind == "pair" && Calls.Name(a.Field("key")!) == "cors");
        }

        return isAny && string.Equals(name, "Access-Control-Allow-Origin", StringComparison.OrdinalIgnoreCase);
    }
}
