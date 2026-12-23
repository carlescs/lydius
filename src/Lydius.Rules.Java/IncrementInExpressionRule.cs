using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a[i++]</c> and <c>f(--b)</c>.
/// </summary>
[LydiusRule(
    "java/increment-in-expression",
    FindingKind.Sast,
    "Increment inside an expression",
    Severity.Low,
    "a[i++] and f(--b).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-881",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class IncrementInExpressionRule() : JavaNodeRule("update_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Outer(node)?.Kind is not ("expression_statement" or "for_statement" or "lambda_expression") ? At(node, "Easily overlooked. Do it on a line of its own.") : null;
}
