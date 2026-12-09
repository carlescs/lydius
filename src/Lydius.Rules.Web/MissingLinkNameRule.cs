using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Links without an accessible name: an <c>&lt;a&gt;</c> with an <c>href</c> (written or bound) or a
/// <c>routerLink</c> whose content has no text, no image with alt text and no <c>&lt;svg&gt;</c> title, and that has no
/// <c>aria-label</c>, <c>aria-labelledby</c> or <c>title</c>. Screen readers read the URL, or just "link". Content filled
/// in at run time and hidden links are left out, as in <see cref="MissingButtonNameRule"/>.
/// </summary>
[LydiusRule(
    "html/missing-link-name",
    FindingKind.Sast,
    "Link without a name",
    Severity.Low,
    "<a href> elements without text, an image with alt text, aria-label, aria-labelledby or title (WCAG 2.4.4, 4.1.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context.html",
    Group = "Accessibility")]
public sealed class MissingLinkNameRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName == "a" && (element.Has("href") || element.Has("routerLink"))
                && !Accessibility.HasContentName(element) && !Accessibility.HasNamingAttribute(element) && !Accessibility.IsHidden(element))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    "This link has no text or label, so screen readers read its URL or just \"link\" (WCAG 2.4.4, 4.1.2). Add text, alt text to its image, or an aria-label that says where it goes.");
            }
        }
    }
}
