using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Records with array components that do not override <c>equals</c>: two with the same elements are not equal.
/// </summary>
[LydiusRule(
    "java/record-with-array",
    FindingKind.Sast,
    "Record with an array and no equals",
    Severity.Medium,
    "Records with array components that do not override equals: two with the same elements are not equal.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6218",
    Group = "Reliability")]
public sealed class RecordWithArrayRule() : JavaNodeRule("record_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Parameters(node).Exists(p => p.Field("type")?.Kind == "array_type" || p.Kind == "spread_parameter") && J.MethodNamed(node, "equals", 1) is null ? At(node.Field("name")!, "Two records with the same elements are not equal. Override equals and hashCode, or use a List.") : null;
}
