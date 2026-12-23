using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring Security voters and <c>hasPermission</c> methods whose body only returns <c>ACCESS_GRANTED</c> or
/// <c>true</c>.
/// </summary>
[LydiusRule(
    "java/access-decision-always-granted",
    FindingKind.Sast,
    "Permission check that always grants",
    Severity.High,
    "Spring Security voters and hasPermission methods whose body only returns ACCESS_GRANTED or true.",
    HelpUri = "https://cwe.mitre.org/data/definitions/285.html",
    Group = "Authentication")]
public sealed class AccessDecisionAlwaysGrantedRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && node.Field("body") is { } body && J.Only(body) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault() is { } result && (name.Text == "vote" && J.Parameters(node).Count == 3 && result.Text.EndsWith("ACCESS_GRANTED", StringComparison.Ordinal) || name.Text == "hasPermission" && J.Parameters(node).Count is 3 or 4 && result.Kind == "true") ? At(name, "Everyone gets access (CWE-285). Check the user, or abstain.") : null;
}
