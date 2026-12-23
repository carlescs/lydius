using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text += …</c> in a loop for a <c>String</c> declared outside it.
/// </summary>
[LydiusRule(
    "java/string-concatenation-in-loop",
    FindingKind.Sast,
    "Text built with + in a loop",
    Severity.Low,
    "text += … in a loop for a String declared outside it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1643",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class StringConcatenationInLoopRule() : JavaNodeRule("assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("left") is { Kind: "identifier" } name && J.VariableOf(name) is { Type: { } type } variable && J.Simple(type) == "String" && type.Kind != "array_type" && (J.Op(node) == "+=" || J.Op(node) == "=" && node.Field("right") is { Kind: "binary_expression" } sum && J.Op(sum) == "+" && sum.Field("left")?.Text == name.Text) && node.Ancestors().TakeWhile(a => a.StartIndex > variable.Scope.StartIndex).Any(J.IsLoop) && !LeavesLoop(node) ? At(node, "Each round copies the whole text. Use a StringBuilder.") : null;

    private static bool LeavesLoop(JavaNode node) => node.Parent is { } statement && J.IsJump(J.Sibling(statement, 1));
}
