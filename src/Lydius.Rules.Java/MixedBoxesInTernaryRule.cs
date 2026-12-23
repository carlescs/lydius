using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>flag ? integer : dbl</c> turns both into <c>double</c>, and throws for <c>null</c>.
/// </summary>
[LydiusRule(
    "java/mixed-boxes-in-ternary",
    FindingKind.Sast,
    "Different number types in a conditional expression",
    Severity.Medium,
    "flag ? integer : dbl turns both into double, and throws for null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2154",
    Group = "Reliability")]
public sealed class MixedBoxesInTernaryRule() : JavaNodeRule("ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsBoxed(node.Field("consequence")) && J.IsBoxed(node.Field("alternative")) && J.Simple(J.TypeOf(node.Field("consequence"))) != J.Simple(J.TypeOf(node.Field("alternative"))) ? At(node, "Both values become the wider type, and null throws. Cast them to a common type.") : null;
}
