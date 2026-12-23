using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>onClick</c> on elements such as <c>div</c> without a role, <c>tabIndex</c> and key handler; and
/// <c>onMouseOver</c> without <c>onFocus</c>.
/// </summary>
[LydiusRule(
    "typescript/click-without-key",
    FindingKind.Sast,
    "Mouse handler that the keyboard cannot reach",
    Severity.Low,
    "onClick on elements such as div without a role, tabIndex and key handler; and onMouseOver without onFocus.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1082",
    Group = "Accessibility")]
public sealed class ClickWithoutKeyRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (!Jsx.IsHtml(node) || Jsx.HasSpread(node) || Jsx.IsHidden(node))
        {
            return null;
        }

        if (Jsx.Handles(node, "onClick", "onDoubleClick") && !Jsx.IsInteractive(node) && Jsx.Tag(node) is not ("form" or "a" or "body") && !Jsx.Handles(node, "onKeyDown", "onKeyUp", "onKeyPress") && !StopsOnly(node))
        {
            return At(node, $"Nobody can use this {Jsx.Tag(node)} with the keyboard. Use a button.");
        }

        return Jsx.Handles(node, "onMouseOver") && !Jsx.Handles(node, "onFocus") || Jsx.Handles(node, "onMouseOut") && !Jsx.Handles(node, "onBlur") ? At(node, "This only works with a mouse. Do the same on focus and blur.") : null;
    }

    /// <summary>Handlers that only stop the event are not something to use.</summary>
    private static bool StopsOnly(TsNode node) => Jsx.ValueNode(Jsx.Attribute(node, "onClick")) is { } handler && Calls.IsFunction(handler) && handler.Field("body") is { } body && body.Text.Contains("stopPropagation", StringComparison.Ordinal) && body.Descendants("call_expression").Append(body).Count(c => c.Kind == "call_expression") == 1;
}
