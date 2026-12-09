using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Elements that keyboard users can focus inside (or on) an element with <c>aria-hidden="true"</c>: focus lands on
/// something screen readers do not announce. Links with an <c>href</c>, buttons and fields that are not disabled,
/// frames, <c>contenteditable</c> and a <c>tabindex</c> of 0 or more count; <c>tabindex="-1"</c>, a bound
/// <c>tabindex</c> and elements inside <c>inert</c> are left out.
/// </summary>
[LydiusRule(
    "html/aria-hidden-focusable",
    FindingKind.Sast,
    "Focusable element hidden from screen readers",
    Severity.Low,
    "Focusable elements on or inside an element with aria-hidden=\"true\" (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value.html",
    Group = "Accessibility")]
public sealed class AriaHiddenFocusableRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (!Accessibility.IsFocusable(element) || element.Has("inert"))
            {
                continue;
            }

            var ancestors = element.Ancestors().ToList();
            if (ancestors.Any(a => a.Has("inert")))
            {
                continue;
            }

            if (Accessibility.IsAriaHidden(element) || ancestors.Any(Accessibility.IsAriaHidden))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"This <{element.TagName}> can take keyboard focus but is inside aria-hidden=\"true\", so screen readers say nothing when it is focused (WCAG 4.1.2). Remove aria-hidden, or take it out of the tab order with tabindex=\"-1\" or inert.");
            }
        }
    }
}
