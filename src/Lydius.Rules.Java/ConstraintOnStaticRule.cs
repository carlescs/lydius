using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@NotNull</c>, <c>@Size</c>… on <c>static</c> fields: Bean Validation never looks at them.
/// </summary>
[LydiusRule(
    "java/constraint-on-static",
    FindingKind.Sast,
    "Validation annotation on a static field",
    Severity.Medium,
    "@NotNull, @Size… on static fields: Bean Validation never looks at them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8954",
    Group = "Reliability")]
public sealed class ConstraintOnStaticRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "static") && J.Annotation(node, "NotNull", "NotBlank", "NotEmpty", "Size", "Min", "Max", "Pattern", "Valid", "Email", "Positive") is { } annotation && node.Tree.TypeImports.GetValueOrDefault(J.AnnotationName(annotation), string.Empty).Contains("validation", StringComparison.Ordinal) ? At(annotation, "Bean Validation never looks at static fields. Remove it, or static.") : null;
}
