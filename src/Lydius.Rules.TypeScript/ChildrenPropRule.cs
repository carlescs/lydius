using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;A children={…} /&gt;</c> instead of nesting them.
/// </summary>
[LydiusRule(
    "typescript/children-prop",
    FindingKind.Sast,
    "children passed as a prop",
    Severity.Info,
    "<A children={…} /> instead of nesting them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6748",
    Group = "React",
    IsCodeSmell = true)]
public sealed class ChildrenPropRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text == "children" && node.Parent?.Kind is "jsx_opening_element" or "jsx_self_closing_element" && Jsx.ValueNode(node)?.Kind is not ("arrow_function" or "function_expression") ? At(node, "Put it between the tags.") : null;
}
