using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>final</c> fields with a constant value that are not <c>static</c>.
/// </summary>
[LydiusRule(
    "java/constant-instance-field",
    FindingKind.Sast,
    "Constant kept in every object",
    Severity.Info,
    "final fields with a constant value that are not static.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1170",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ConstantInstanceFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "final") && !J.Has(node, "static") && !J.Annotations(node).Any() && node.Field("declarator")?.Field("value") is { } value && J.IsLiteral(value) && !J.IsNull(value) && J.Owner(node)?.Kind is "class_declaration" or "enum_declaration" ? At(node.Field("declarator")!, "Every object keeps the same value. Make it static.") : null;
}
