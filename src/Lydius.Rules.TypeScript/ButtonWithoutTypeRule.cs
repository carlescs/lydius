using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;button&gt;</c> in a <c>&lt;form&gt;</c> without <c>type</c>: it submits the form.
/// </summary>
[LydiusRule(
    "typescript/button-without-type",
    FindingKind.Sast,
    "Button without a type in a form",
    Severity.Low,
    "<button> in a <form> without type: it submits the form.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9011",
    Group = "Reliability")]
public sealed class ButtonWithoutTypeRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "button" && (!Jsx.Has(node, "type") && Jsx.Around(node).Any(e => Jsx.Tag(e) == "form") || Jsx.Attribute(node, "type") is not null && Jsx.Value(node, "type") is { } type && type is not ("button" or "submit" or "reset")) ? At(node, "It submits the form. Write type=\"button\", or type=\"submit\" when that is meant.") : null;
}
