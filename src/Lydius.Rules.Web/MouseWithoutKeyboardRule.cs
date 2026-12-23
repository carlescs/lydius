using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>mouseover</c> without <c>focus</c>, and <c>mouseout</c> without <c>blur</c> (WCAG 2.1.1).
/// </summary>
[LydiusRule(
    "html/mouse-without-keyboard",
    FindingKind.Sast,
    "Mouse event without one for the keyboard",
    Severity.Low,
    "mouseover without focus, and mouseout without blur (WCAG 2.1.1).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/keyboard.html",
    Group = "Accessibility")]
public sealed class MouseWithoutKeyboardRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element)
    {
        if (Html.Handles(element, "mouseover") && !Html.Handles(element, "focus", "focusin"))
        {
            return At(element.Tag, "Keyboard users never see this. Handle focus too.");
        }

        return Html.Handles(element, "mouseout") && !Html.Handles(element, "blur", "focusout") ? At(element.Tag, "Keyboard users never see this. Handle blur too.") : null;
    }
}
