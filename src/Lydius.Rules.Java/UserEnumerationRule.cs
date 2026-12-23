using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setHideUserNotFoundExceptions(false)</c> of Spring Security.
/// </summary>
[LydiusRule(
    "java/user-enumeration",
    FindingKind.Sast,
    "Sign-in that says whether a user exists",
    Severity.Medium,
    "setHideUserNotFoundExceptions(false) of Spring Security.",
    HelpUri = "https://cwe.mitre.org/data/definitions/204.html",
    Group = "Authentication",
    IsSecurityHotspot = true)]
public sealed class UserEnumerationRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setHideUserNotFoundExceptions" && J.Arg(node, 0)?.Kind == "false" ? At(node, "Attackers learn which users exist (CWE-204). Leave it on.") : null;
}
