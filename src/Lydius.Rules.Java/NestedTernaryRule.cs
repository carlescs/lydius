using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a ? b : c ? d : e</c>.
/// </summary>
[LydiusRule(
    "java/nested-ternary",
    FindingKind.Sast,
    "Conditional expression in another",
    Severity.Low,
    "a ? b : c ? d : e.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3358",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedTernaryRule() : JavaNodeRule("ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Outer(node) is { Kind: "ternary_expression" } ? At(node, "Hard to read. Use if, or a switch.") : null;
}
