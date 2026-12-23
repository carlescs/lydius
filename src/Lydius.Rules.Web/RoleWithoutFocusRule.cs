using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>role="button"</c> with a click and without <c>tabindex</c>.
/// </summary>
[LydiusRule(
    "html/role-without-focus",
    FindingKind.Sast,
    "Control that the keyboard cannot reach",
    Severity.Medium,
    "role=\"button\" with a click and without tabindex.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6852",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class RoleWithoutFocusRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.Role(element) is { Length: > 0 } role && Aria.IsInteractiveRole(role) && Html.IsStandard(element) && !Html.IsInteractive(element) && !element.Has("tabindex") && !element.Has("contenteditable") && Html.Handles(element, "click", "mousedown", "keydown") && role is not ("option" or "menuitem" or "treeitem" or "gridcell" or "tab") && element.Value("aria-disabled") != "true" ? At(element.Tag, $"Keyboard users cannot reach this {role}. Add tabindex=\"0\", or use the element that has the role.") : null;
}
