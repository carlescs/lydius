using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring Security's <c>sessionFixation().none()</c>: a session id that an attacker planted stays valid.
/// </summary>
[LydiusRule(
    "java/session-fixation",
    FindingKind.Sast,
    "Session kept after sign-in",
    Severity.High,
    "Spring Security's sessionFixation().none(): a session id that an attacker planted stays valid.",
    HelpUri = "https://cwe.mitre.org/data/definitions/384.html",
    Group = "Authentication")]
public sealed class SessionFixationRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "none" && J.Receiver(node) is { } receiver && J.Name(receiver) == "sessionFixation" || J.Name(node) == "sessionFixation" && J.Arg(node, 0)?.Text is { } text && (text.EndsWith(".none()", StringComparison.Ordinal) || text.EndsWith("::none", StringComparison.Ordinal)) ? At(node, "An attacker who planted the session id is then signed in too (CWE-384). Use migrateSession().") : null;
}
