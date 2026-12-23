using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a.toLowerCase().equals(b.toLowerCase())</c>.
/// </summary>
[LydiusRule(
    "java/case-changed-for-comparison",
    FindingKind.Sast,
    "Case changed only to compare",
    Severity.Low,
    "a.toLowerCase().equals(b.toLowerCase()).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1157",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class CaseChangedForComparisonRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && (IsCased(J.Receiver(node)) && (IsCased(J.Arg(node, 0)) || J.Arg(node, 0)?.Kind == "string_literal") || J.Receiver(node)?.Kind == "string_literal" && IsCased(J.Arg(node, 0))) ? At(node, "Use equalsIgnoreCase.") : null;

    private static bool IsCased(JavaNode? node) => node is not null && J.Name(node) is "toLowerCase" or "toUpperCase" && J.Args(node!).Count == 0;
}
