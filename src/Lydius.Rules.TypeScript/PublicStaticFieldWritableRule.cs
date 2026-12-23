using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>static</c> fields that are neither <c>readonly</c> nor private.
/// </summary>
[LydiusRule(
    "typescript/public-static-field-writable",
    FindingKind.Sast,
    "Public static field that anyone can change",
    Severity.Low,
    "static fields that are neither readonly nor private.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1444",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class PublicStaticFieldWritableRule() : TypeScriptNodeRule("public_field_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.Any(c => c.Kind == "static") && !node.Children.Any(c => c.Kind == "readonly") && node.Field("name") is { Kind: "property_identifier" } name && !node.NamedChildren.Any(c => c.Kind is "accessibility_modifier" && c.Text is "private" or "protected" || c.Kind == "decorator") && node.Tree.Dialect != TsDialect.JavaScript
            && !node.Tree.Nodes("member_expression").Any(m => m.Field("property")?.Text == name.Text && m.Parent is { Kind: "assignment_expression" or "augmented_assignment_expression" or "update_expression" })
            ? At(name, $"Any code can replace {name.Text} for everyone. Make it readonly.")
            : null;
}
