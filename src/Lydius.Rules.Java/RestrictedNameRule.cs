using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Variables, fields and types named <c>var</c>, <c>record</c>, <c>yield</c>, <c>sealed</c>, <c>permits</c> or
/// <c>_</c>.
/// </summary>
[LydiusRule(
    "java/restricted-name",
    FindingKind.Sast,
    "Name that Java uses itself",
    Severity.Low,
    "Variables, fields and types named var, record, yield, sealed, permits or _.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6213",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class RestrictedNameRule() : JavaNodeRule("variable_declarator", "class_declaration", "method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && name.Text is "yield" or "sealed" or "permits" or "enum" or "_" || node.Kind != "method_declaration" && node.Field("name")?.Text is "var" or "record" ? At(node.Field("name")!, "Java gives this word a meaning. Choose another name.") : null;
}
