using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@RequestMapping</c> on a method without <c>method</c>, or with a method that only reads next to one that
/// writes.
/// </summary>
[LydiusRule(
    "java/route-without-method",
    FindingKind.Sast,
    "Route that takes every HTTP method",
    Severity.Low,
    "@RequestMapping on a method without method, or with a method that only reads next to one that writes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/352.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class RouteWithoutMethodRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Annotation(node, "RequestMapping") is { } mapping && node.Tree.TypeImports.GetValueOrDefault("RequestMapping") != "org.springframework.web.bind.annotation.none" && (J.Element(mapping, "method") is not { } methods ? J.Annotation(J.Owner(node), "RequestMapping") is not { } outer || J.Element(outer, "method") is null : methods.Text.Contains("GET", StringComparison.Ordinal) && (methods.Text.Contains("POST", StringComparison.Ordinal) || methods.Text.Contains("DELETE", StringComparison.Ordinal))))
        {
            return At(mapping, "A link can then do what a form should (CWE-352). Use @GetMapping, @PostMapping…");
        }

        return null;
    }
}
