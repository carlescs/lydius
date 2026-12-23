using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>request.getRequestedSessionId()</c>: it is what the caller sent, valid or not.
/// </summary>
[LydiusRule(
    "java/session-id-from-request",
    FindingKind.Sast,
    "Session id taken from the request",
    Severity.High,
    "request.getRequestedSessionId(): it is what the caller sent, valid or not.",
    HelpUri = "https://cwe.mitre.org/data/definitions/807.html",
    Group = "Authentication")]
public sealed class SessionIdFromRequestRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "getRequestedSessionId" && J.Args(node).Count == 0 ? At(node, "The caller can send any id (CWE-807). Use request.getSession().getId().") : null;
}
