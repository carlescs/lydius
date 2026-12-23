using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>private int a = 0;</c>, <c>private String b = null;</c>.
/// </summary>
[LydiusRule(
    "java/default-field-initializer",
    FindingKind.Sast,
    "Field set to the value it already has",
    Severity.Info,
    "private int a = 0;, private String b = null;.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3052",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultFieldInitializerRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "final") && node.Fields("declarator").FirstOrDefault(d => d.Field("value") is { } value && (J.IsNull(value) || value.Kind == "false" && node.Field("type")?.Kind == "boolean_type" || value.Text is "0" or "0L" && node.Field("type")?.Kind == "integral_type")) is { } declarator && !J.Annotations(node).Any() ? At(declarator, "Fields start with this value anyway.") : null;
}
