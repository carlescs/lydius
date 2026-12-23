using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Local variables with the name of a field of the class (parameters are left out).
/// </summary>
[LydiusRule(
    "java/shadowed-field",
    FindingKind.Sast,
    "Local variable that hides a field",
    Severity.Low,
    "Local variables with the name of a field of the class (parameters are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1117",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ShadowedFieldRule() : JavaNodeRule("variable_declarator")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "local_variable_declaration" } && node.Field("name") is { } name && J.Method(node) is { Kind: "method_declaration" } method && !J.Has(method, "static") && J.Members(J.Owner(method)).Any(m => m.Kind == "field_declaration" && m.Fields("declarator").Any(d => d.Field("name")?.Text == name.Text)) ? At(name, $"This hides the field {name.Text}. Rename one of them.") : null;
}
