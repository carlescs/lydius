using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// The attribute only works on the element that has the keyboard focus.
/// </summary>
[LydiusRule(
    "html/aria-activedescendant-not-focusable",
    FindingKind.Sast,
    "aria-activedescendant on an element without focus",
    Severity.Low,
    "The attribute only works on the element that has the keyboard focus.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6823",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AriaActivedescendantNotFocusableRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Has("aria-activedescendant") && Html.IsStandard(element) && !Html.IsInteractive(element) && !element.Has("tabindex") && !element.Has("contenteditable") ? At(element.Tag, "It only works on the element with the focus. Add tabindex=\"0\".") : null;
}
