using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages without a <c>&lt;title&gt;</c>, or with a blank one: screen readers announce the title first, and it names
/// the tab and the bookmark. A bound title counts. Templates without an <c>&lt;html&gt;</c> element are not pages, and
/// an <c>&lt;svg&gt;</c>'s <c>&lt;title&gt;</c> is not the page's.
/// </summary>
[LydiusRule(
    "html/missing-title",
    FindingKind.Sast,
    "Page without a title",
    Severity.Low,
    "<html> documents without a non-blank <title> (WCAG 2.4.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/page-titled.html",
    Group = "Accessibility")]
public sealed class MissingTitleRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var elements = tree.Elements().ToList();
        var titled = elements.Any(e => e.TagName == "title" && !e.Ancestors().Any(a => a.TagName == "svg")
            && (Accessibility.HasContentName(e) || e.Node.Descendants().Any(n => n.Kind is "raw_text" && !string.IsNullOrWhiteSpace(n.Text))));
        foreach (var html in elements.Where(e => e.TagName == "html"))
        {
            ct.ThrowIfCancellationRequested();
            if (!titled)
            {
                yield return new WebRuleMatch(
                    html.Tag,
                    "This page has no <title>, so screen readers, tabs and bookmarks cannot name it (WCAG 2.4.2). Add a <title> in <head> that says what the page is.");
            }
        }
    }
}
