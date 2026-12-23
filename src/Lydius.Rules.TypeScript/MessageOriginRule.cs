using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>postMessage(…, '*')</c>, and <c>message</c> listeners on <c>window</c> that never look at the event's
/// <c>origin</c>.
/// </summary>
[LydiusRule(
    "typescript/message-origin",
    FindingKind.Sast,
    "Message sent to, or taken from, any origin",
    Severity.Medium,
    "postMessage(…, '*'), and message listeners on window that never look at the event's origin.",
    HelpUri = "https://developer.mozilla.org/docs/Web/API/Window/postMessage#security_concerns",
    Group = "Security")]
public sealed class MessageOriginRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) == "postMessage" && Ts.Args(node) is [_, var target, ..] && TsSyntaxTree.StringValue(target) == "*")
        {
            return At(target, "Whatever page is in that window gets the message. Name the origin.");
        }

        return Ts.Callee(node) is "window.addEventListener" or "addEventListener" or "globalThis.addEventListener" && Ts.Args(node) is [var type, var listener, ..] && TsSyntaxTree.StringValue(type) == "message"
            && Calls.IsFunction(listener) && Ts.Parameters(listener).Count > 0 && listener.Field("body") is { } body && !body.Descendants().Any(n => n.Text is "origin" or "source" or "isTrusted" or "ports")
            && !node.Tree.Nodes("call_expression").Any(c => Ts.Callee(c) is "importScripts" or "self.postMessage")
            ? At(node, "Any page that holds this window can send this. Check event.origin first.")
            : null;
    }
}
