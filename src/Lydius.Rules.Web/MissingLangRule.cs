using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages whose <c>&lt;html&gt;</c> element has no <c>lang</c> attribute (written or bound): screen readers pick a
/// voice for the wrong language, and browsers cannot offer to translate. Templates without an <c>&lt;html&gt;</c>
/// element are not pages and are not reported.
/// </summary>
[LydiusRule(
    "html/missing-lang",
    FindingKind.Sast,
    "Page without a language",
    Severity.Low,
    "<html> elements without a lang attribute (WCAG 3.1.1).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page.html",
    Group = "Accessibility")]
public sealed class MissingLangRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements().Where(e => e.TagName == "html"))
        {
            if (!element.Has("lang") && !element.Has("xml:lang") || element.Value("lang") is "")
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    "The <html> element has no lang attribute, so screen readers may read the page in the wrong language (WCAG 3.1.1). Add lang=\"en\" (or the page's language).");
            }
        }
    }
}
