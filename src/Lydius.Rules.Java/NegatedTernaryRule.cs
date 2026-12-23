using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>!a ? b : c</c>, which <c>a ? c : b</c> says.
/// </summary>
[LydiusRule(
    "java/negated-ternary",
    FindingKind.Sast,
    "Conditional expression with a negated condition",
    Severity.Info,
    "!a ? b : c, which a ? c : b says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9435",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NegatedTernaryRule() : JavaNodeRule("ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Inner(node.Field("condition")!) is { Kind: "unary_expression" } condition && J.Op(condition) == "!" ? At(node, "Swap the two values and remove the !.") : null;
}
