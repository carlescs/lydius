using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Braces in a method that belong to no statement.
/// </summary>
[LydiusRule(
    "java/nested-block",
    FindingKind.Sast,
    "Block without a statement",
    Severity.Low,
    "Braces in a method that belong to no statement.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1199",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedBlockRule() : JavaNodeRule("block")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "block" } ? At(node, "Move this to a method, or remove the braces.") : null;
}
