using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>} if (b) {</c>, where an <c>else</c> may be missing.
/// </summary>
[LydiusRule(
    "java/joined-conditionals",
    FindingKind.Sast,
    "if on the line where another ends",
    Severity.Medium,
    "} if (b) {, where an else may be missing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3972",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class JoinedConditionalsRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Sibling(node, -1) is { Kind: "if_statement" } before && before.EndLine == node.StartLine && before.EndLine > before.StartLine ? At(node, "An else may be missing. Add it, or start a new line.") : null;
}
