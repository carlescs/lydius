using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>((a))</c>.
/// </summary>
[LydiusRule(
    "java/redundant-parentheses",
    FindingKind.Sast,
    "Parentheses twice",
    Severity.Info,
    "((a)).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1110",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantParenthesesRule() : JavaNodeRule("parenthesized_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "parenthesized_expression" } inner && inner.NamedChildren.FirstOrDefault()?.Kind != "assignment_expression" ? At(node, "One pair is enough.") : null;
}
