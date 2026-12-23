using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Passport's <c>authenticate</c> followed by a handler of its own in a file that never calls <c>regenerate</c>: a
/// session id planted before sign-in stays valid after it.
/// </summary>
[LydiusRule(
    "typescript/session-fixation",
    FindingKind.Sast,
    "Session kept through sign-in",
    Severity.Medium,
    "Passport's authenticate followed by a handler of its own in a file that never calls regenerate: a session id planted before sign-in stays valid after it.",
    HelpUri = "https://cwe.mitre.org/data/definitions/384.html",
    Group = "Authentication",
    IsSecurityHotspot = true)]
public sealed class SessionFixationRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "passport.authenticate" && node.Parent is { Kind: "arguments", Parent: { } route } && Calls.CalleeName(route) is "post" or "get" && Ts.Args(route) is [.., { } last] && Calls.IsFunction(last) && Ts.Args(node) is [var strategy, ..] && TsSyntaxTree.StringValue(strategy) is "local"
            && !(Ts.Args(node) is [_, var options, ..] && Ts.Option(options, "session") is { Kind: "false" }) && !node.Tree.Nodes("property_identifier").Any(p => p.Text is "regenerate" or "sessionFixation" or "cookieSession")
            ? At(node, "A session id somebody planted before sign-in is still good after it. Call req.session.regenerate() first (Passport 0.6 and later do).")
            : null;
}
