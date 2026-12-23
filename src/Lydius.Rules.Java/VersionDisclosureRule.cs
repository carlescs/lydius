using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Server</c> and <c>X-Powered-By</c> headers with a constant value.
/// </summary>
[LydiusRule(
    "java/version-disclosure",
    FindingKind.Sast,
    "Server that says what it runs on",
    Severity.Low,
    "Server and X-Powered-By headers with a constant value.",
    HelpUri = "https://cwe.mitre.org/data/definitions/200.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class VersionDisclosureRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "setHeader" or "addHeader" or "header" && J.Args(node) is [{ } name, { } value] && J.Text(name)?.ToUpperInvariant() is "X-POWERED-BY" or "SERVER" && J.Text(value) is { Length: > 0 } ? At(node, "Attackers look for known weaknesses of this version (CWE-200). Do not send it.") : null;
}
