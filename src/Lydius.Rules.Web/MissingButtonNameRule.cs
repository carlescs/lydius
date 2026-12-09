using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Buttons without an accessible name: a <c>&lt;button&gt;</c> with no text, no image with alt text, no
/// <c>&lt;svg&gt;</c> title and no <c>aria-label</c>, <c>aria-labelledby</c> or <c>title</c> (icon-only buttons), and an
/// <c>&lt;input type="button"&gt;</c> without a <c>value</c>. Screen readers announce just "button". Content filled in at
/// run time (custom elements such as <c>&lt;mat-icon&gt;</c>, <c>[innerHTML]</c>, <c>&lt;ng-content&gt;</c>) and
/// hidden buttons are left out.
/// </summary>
[LydiusRule(
    "html/missing-button-name",
    FindingKind.Sast,
    "Button without a name",
    Severity.Low,
    "<button> elements without text, aria-label, aria-labelledby or title, and <input type=\"button\"> without a value (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value.html",
    Group = "Accessibility")]
public sealed class MissingButtonNameRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            var unnamed = element.TagName switch
            {
                "button" => !Accessibility.HasContentName(element),
                "input" => !element.IsBound("type") && string.Equals(element.Value("type"), "button", StringComparison.OrdinalIgnoreCase)
                    && !Accessibility.HasValue(element, "value"),
                _ => false,
            };
            if (unnamed && !Accessibility.HasNamingAttribute(element) && !Accessibility.IsHidden(element))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"This <{element.TagName}> has no text or label, so screen readers announce only \"button\" (WCAG 4.1.2). Add text, or an aria-label that says what it does.");
            }
        }
    }
}
