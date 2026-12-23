using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return;</c> as the last statement of a method, and <c>continue;</c> as the last of a loop.
/// </summary>
[LydiusRule(
    "java/redundant-jump",
    FindingKind.Sast,
    "Jump that does nothing",
    Severity.Info,
    "return; as the last statement of a method, and continue; as the last of a loop.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3626",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantJumpRule() : JavaNodeRule("return_statement", "continue_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !node.NamedChildren.Any() && IsLast(node) && node.Parent?.Parent?.Kind != "lambda_expression" ? At(node, "The code ends here anyway. Remove it.") : null;

    private static bool IsLast(JavaNode node) => J.Sibling(node, 1) is null && node.Parent is { Kind: "block" } body && (node.Kind == "return_statement" ? body.Parent?.Kind is "method_declaration" && J.Statements(body).Count > 1 : J.IsLoop(body.Parent) && J.Statements(body).Count > 1);
}
