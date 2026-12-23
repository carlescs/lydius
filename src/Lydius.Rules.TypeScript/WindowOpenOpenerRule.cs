using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>window.open</c> of an external address without <c>noopener</c>: that page can send this one somewhere else.
/// </summary>
[LydiusRule(
    "typescript/window-open-opener",
    FindingKind.Sast,
    "Opened window can control this one",
    Severity.Low,
    "window.open of an external address without noopener: that page can send this one somewhere else.",
    HelpUri = "https://developer.mozilla.org/docs/Web/API/Window/open#noopener",
    Group = "Security")]
public sealed class WindowOpenOpenerRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "window.open" or "globalThis.open" && Ts.Args(node) is [var url, ..] and var args && TsSyntaxTree.StringValue(url) is { } address && (address.StartsWith("http", StringComparison.Ordinal) || address.StartsWith("//", StringComparison.Ordinal))
            && (args.Count < 3 || TsSyntaxTree.StringValue(args[2]) is { } features && !features.Contains("noopener", StringComparison.Ordinal) && !features.Contains("noreferrer", StringComparison.Ordinal)) && (args.Count < 2 || TsSyntaxTree.StringValue(args[1]) is not ("_self" or "_top" or "_parent"))
            ? At(node, "The page that opens can change the address of this one. Pass 'noopener' as the third argument.")
            : null;
}
