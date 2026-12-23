using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;label&gt;</c> without <c>htmlFor</c> and without a field inside, or without text.
/// </summary>
[LydiusRule(
    "typescript/label-without-control",
    FindingKind.Sast,
    "Label without a field or text",
    Severity.Low,
    "JSX <label> without htmlFor and without a field inside, or without text.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6853",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class LabelWithoutControlRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Jsx.Tag(node) != "label" || Jsx.HasSpread(node))
        {
            return null;
        }

        if (!Jsx.HasContent(node))
        {
            return At(node, "The label says nothing. Add a text.");
        }

        return Jsx.Attribute(node, "htmlFor") is null && !Jsx.Inside(node).Any(e => Jsx.Tag(e) is "input" or "select" or "textarea" or "meter" or "progress" or "output" or "button" || !Jsx.IsHtml(e)) && !Jsx.Children(node).Exists(c => c.Kind == "jsx_expression" && c.Descendants().Any(d => d.Kind is "call_expression" or "jsx_element" or "jsx_self_closing_element" || d.Text is "children" or "props.children")) ? At(node, "The label belongs to no field. Add htmlFor, or put the field inside.") : null;
    }
}
