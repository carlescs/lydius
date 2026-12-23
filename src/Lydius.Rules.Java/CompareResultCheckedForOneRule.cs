using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a.compareTo(b) == 1</c>: only the sign means something.
/// </summary>
[LydiusRule(
    "java/compare-result-checked-for-one",
    FindingKind.Sast,
    "compareTo compared with a fixed number",
    Severity.Medium,
    "a.compareTo(b) == 1: only the sign means something.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2200",
    Group = "Reliability")]
public sealed class CompareResultCheckedForOneRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && node.Field("left") is { } left && J.Name(left) is "compareTo" or "compare" or "compareToIgnoreCase" && J.Integer(node.Field("right")) is { } value && value != 0 ? At(node, "Only the sign means something. Use > 0 or < 0.") : null;
}
