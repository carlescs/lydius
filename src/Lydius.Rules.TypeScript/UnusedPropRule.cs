using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Members of the props type that a component's <c>{ … }</c> leaves out. Only types that this file uses once and does
/// not export are checked.
/// </summary>
[LydiusRule(
    "typescript/unused-prop",
    FindingKind.Sast,
    "Component property that is never used",
    Severity.Low,
    "Members of the props type that a component's { … } leaves out. Only types that this file uses once and does not export are checked.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6767",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedPropRule() : TypeScriptNodeRule("object_pattern")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.Any(c => c.Kind == "rest_pattern") || node.Parent is not { Kind: "required_parameter" } parameter || parameter.Field("type")?.NamedChildren.FirstOrDefault() is not { Kind: "type_identifier" } type
            || Ts.Count(node.Tree, type.Text) != 2 || !node.Tree.Nodes("jsx_opening_element", "jsx_self_closing_element").Any())
        {
            return null;
        }

        var declaration = node.Tree.Nodes("interface_declaration", "type_alias_declaration").FirstOrDefault(d => d.Field("name")?.Text == type.Text);
        if (declaration is null || declaration.Parent?.Kind == "export_statement" || (declaration.Field("body") ?? declaration.Field("value")) is not { Kind: "interface_body" or "object_type" } body)
        {
            return null;
        }

        var used = node.NamedChildren.Select(c => c.Kind == "pair_pattern" ? c.Field("key")?.Text : c.Field("left")?.Text ?? c.Text).ToHashSet(StringComparer.Ordinal);
        return body.NamedChildren.FirstOrDefault(m => m.Kind == "property_signature" && !used.Contains(m.Field("name")?.Text)) is { } unused ? At(unused, $"The component never uses {unused.Field("name")!.Text}. Remove it.") : null;
    }
}
