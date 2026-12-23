using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>sorted(Math::max)</c> and <c>sort(Integer::sum)</c> compile, but give an order that makes no sense.
/// </summary>
[LydiusRule(
    "java/not-a-comparator",
    FindingKind.Sast,
    "Method that is no comparator used as one",
    Severity.High,
    "sorted(Math::max) and sort(Integer::sum) compile, but give an order that makes no sense.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9400",
    Group = "Reliability")]
public sealed class NotAComparatorRule() : JavaNodeRule("method_reference")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is "Math::max" or "Math::min" or "Integer::max" or "Integer::min" or "Integer::sum" or "Math::addExact" or "Math::floorMod" or "Integer::remainderUnsigned" && node.Parent is { Kind: "argument_list", Parent: { Kind: "method_invocation" } call } && J.Name(call) is "sorted" or "sort" or "max" or "min" or "compare" ? At(node, "Its result says nothing about the order. Use Comparator.naturalOrder() or Integer::compare.") : null;
}
