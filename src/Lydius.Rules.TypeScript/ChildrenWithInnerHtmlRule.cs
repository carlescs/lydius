using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Elements with both <c>dangerouslySetInnerHTML</c> and children: React throws.
/// </summary>
[LydiusRule(
    "typescript/children-with-inner-html",
    FindingKind.Sast,
    "children next to dangerouslySetInnerHTML",
    Severity.High,
    "Elements with both dangerouslySetInnerHTML and children: React throws.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6761",
    Group = "React")]
public sealed class ChildrenWithInnerHtmlRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Attribute(node, "dangerouslySetInnerHTML") is not null && (Jsx.Children(node).Count > 0 || Jsx.Attribute(node, "children") is not null) ? At(node, "React throws when an element has both. Remove one.") : null;
}
