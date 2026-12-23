using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a ? f(b) : f(c)</c>, which <c>f(a ? b : c)</c> says.
/// </summary>
[LydiusRule(
    "java/same-call-in-both-branches",
    FindingKind.Sast,
    "Both results of a conditional expression call the same",
    Severity.Info,
    "a ? f(b) : f(c), which f(a ? b : c) says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9358",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SameCallInBothBranchesRule() : JavaNodeRule("ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("consequence") is { Kind: "method_invocation" } first && node.Field("alternative") is { Kind: "method_invocation" } second && J.Name(first) == J.Name(second) && J.Receiver(first)?.Text == J.Receiver(second)?.Text && J.Args(first) is [{ } a] && J.Args(second) is [{ } b] && !J.Same(a, b) ? At(node, $"Call {J.Name(first)} once, with the condition inside.") : null;
}
