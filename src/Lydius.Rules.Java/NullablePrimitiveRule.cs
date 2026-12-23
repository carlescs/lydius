using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Nullable int</c>: it is never <c>null</c>.
/// </summary>
[LydiusRule(
    "java/nullable-primitive",
    FindingKind.Sast,
    "@Nullable on a primitive type",
    Severity.Low,
    "@Nullable int: it is never null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4682",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NullablePrimitiveRule() : JavaNodeRule("method_declaration", "formal_parameter", "field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Kind is "integral_type" or "boolean_type" or "floating_point_type" && J.Annotation(node, "Nullable", "CheckForNull") is { } annotation ? At(annotation, "This type is never null. Use Integer… or remove the annotation.") : null;
}
