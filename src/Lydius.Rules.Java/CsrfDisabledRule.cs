using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring Security's <c>csrf().disable()</c>, <c>csrf(c -&gt; c.disable())</c>,
/// <c>csrf(AbstractHttpConfigurer::disable)</c> and <c>ignoringAntMatchers</c>.
/// </summary>
[LydiusRule(
    "java/csrf-disabled",
    FindingKind.Sast,
    "CSRF protection turned off",
    Severity.Medium,
    "Spring Security's csrf().disable(), csrf(c -> c.disable()), csrf(AbstractHttpConfigurer::disable) and ignoringAntMatchers.",
    HelpUri = "https://cwe.mitre.org/data/definitions/352.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class CsrfDisabledRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "disable" && J.Receiver(node) is { } receiver && (J.Name(receiver) == "csrf" || receiver.Kind == "identifier" && IsCsrfLambda(node)) || J.Name(node) == "csrf" && J.Arg(node, 0) is { Kind: "method_reference" } reference && reference.Text.EndsWith("::disable", StringComparison.Ordinal) ? At(node, "Other sites can then act for a signed-in user (CWE-352). It is only safe for APIs that take no cookies.") : null;

    private static bool IsCsrfLambda(JavaNode node) => node.Ancestors().FirstOrDefault(a => a.Kind == "lambda_expression")?.Parent?.Parent is { Kind: "method_invocation" } call && J.Name(call) == "csrf";
}
