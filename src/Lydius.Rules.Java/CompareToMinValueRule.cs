using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return Integer.MIN_VALUE</c> in <c>compareTo</c> or <c>compare</c>: with its sign changed it is still negative.
/// </summary>
[LydiusRule(
    "java/compare-to-min-value",
    FindingKind.Sast,
    "compareTo that returns Integer.MIN_VALUE",
    Severity.Medium,
    "return Integer.MIN_VALUE in compareTo or compare: with its sign changed it is still negative.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2167",
    Group = "Reliability")]
public sealed class CompareToMinValueRule() : JavaNodeRule("return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text == "Integer.MIN_VALUE" && J.Method(node)?.Field("name")?.Text is "compareTo" or "compare" ? At(node, "Callers that negate it get a negative number again. Return -1.") : null;
}
