using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Optional</c> parameters: callers may still pass <c>null</c>, and have to wrap every value.
/// </summary>
[LydiusRule(
    "java/optional-parameter",
    FindingKind.Sast,
    "Optional as a parameter or field",
    Severity.Low,
    "Optional parameters: callers may still pass null, and have to wrap every value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3553",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OptionalParameterRule() : JavaNodeRule("formal_parameter", "field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Tree.IsType(node.Field("type"), "java.util.Optional") && (node.Kind == "field_declaration" || node.Parent?.Parent is { Kind: "method_declaration" or "constructor_declaration" } method && !J.Annotations(node).Any()) ? At(node, "Write two methods, or accept null and say so. Optional is for results.") : null;
}
