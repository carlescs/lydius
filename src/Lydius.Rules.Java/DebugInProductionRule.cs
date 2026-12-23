using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>e.printStackTrace()</c> and <c>@EnableWebSecurity(debug = true)</c>.
/// </summary>
[LydiusRule(
    "java/debug-in-production",
    FindingKind.Sast,
    "Debugging feature turned on",
    Severity.Medium,
    "e.printStackTrace() and @EnableWebSecurity(debug = true).",
    HelpUri = "https://cwe.mitre.org/data/definitions/489.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class DebugInProductionRule() : JavaNodeRule("method_invocation", "annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "annotation")
        {
            return J.AnnotationName(node) == "EnableWebSecurity" && J.Element(node, "debug")?.Kind == "true" ? At(node, "This logs sessions and headers (CWE-489). Remove it.") : null;
        }

        return J.Name(node) == "printStackTrace" && (J.Args(node).Count == 0 && node.Ancestors().Any(a => a.Kind == "catch_clause") && !J.HasTests(node.Tree) || J.Args(node).Count == 1 && J.Name(J.Arg(node, 0)!) == "getWriter") ? At(node, "This shows how the program works, or gets lost on the console (CWE-489). Use a logger.") : null;
    }
}
