using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>volatile</c> on an array: the reference is safe, its elements are not.
/// </summary>
[LydiusRule(
    "java/volatile-reference",
    FindingKind.Sast,
    "volatile array or object",
    Severity.Low,
    "volatile on an array: the reference is safe, its elements are not.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3077",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VolatileReferenceRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "volatile") && (node.Field("type")?.Kind == "array_type" || node.Tree.IsAnyType(node.Field("type"), "java.util.List", "java.util.Map", "java.util.Set")) ? At(node, "Only the reference is volatile, not what it holds. Use AtomicReferenceArray or a concurrent collection.") : null;
}
