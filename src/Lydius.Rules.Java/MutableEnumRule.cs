using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public fields and setters of enums: all code shares the values.
/// </summary>
[LydiusRule(
    "java/mutable-enum",
    FindingKind.Sast,
    "Enum with fields that change",
    Severity.Low,
    "Public fields and setters of enums: all code shares the values.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3066",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class MutableEnumRule() : JavaNodeRule("field_declaration", "method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "enum_body_declarations" && J.Has(node, "public") && !J.Has(node, "static") && (node.Kind == "field_declaration" && !J.Has(node, "final") || node.Kind == "method_declaration" && node.Field("name")!.Text is { Length: > 3 } name && name.StartsWith("set", StringComparison.Ordinal) && J.Parameters(node).Count == 1) ? At(node, "All code shares the values of an enum. Make its fields private and final.") : null;
}
