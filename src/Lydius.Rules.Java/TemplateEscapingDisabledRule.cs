using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// JMustache's <c>escapeHTML(false)</c> and Freemarker's <c>setAutoEscapingPolicy(DISABLE_AUTO_ESCAPING_POLICY)</c>.
/// </summary>
[LydiusRule(
    "java/template-escaping-disabled",
    FindingKind.Sast,
    "Escaping turned off in templates",
    Severity.Medium,
    "JMustache's escapeHTML(false) and Freemarker's setAutoEscapingPolicy(DISABLE_AUTO_ESCAPING_POLICY).",
    HelpUri = "https://cwe.mitre.org/data/definitions/79.html",
    Group = "Injection",
    IsSecurityHotspot = true)]
public sealed class TemplateEscapingDisabledRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "escapeHTML" && J.Arg(node, 0)?.Kind == "false" || J.Name(node) == "setAutoEscapingPolicy" && J.Arg(node, 0)?.Text.EndsWith("DISABLE_AUTO_ESCAPING_POLICY", StringComparison.Ordinal) == true ? At(node, "Values with HTML in them become part of the page (CWE-79). Leave escaping on.") : null;
}
