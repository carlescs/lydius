using System.Globalization;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>tabindex</c> above 0: the element jumps ahead of everything else in the keyboard order, which rarely matches the
/// order on screen and breaks as soon as the page changes. <c>0</c> and <c>-1</c> are fine; bound values are not read.
/// </summary>
[LydiusRule(
    "html/positive-tabindex",
    FindingKind.Sast,
    "Positive tabindex",
    Severity.Low,
    "Elements with a tabindex greater than 0, which reorders keyboard focus (WCAG 2.4.3).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/focus-order.html",
    Group = "Accessibility")]
public sealed class PositiveTabindexRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.Attribute("tabindex") is { Value: { } value } attribute
                && int.TryParse(value.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var index) && index > 0)
            {
                yield return new WebRuleMatch(
                    attribute.Node,
                    $"tabindex=\"{index}\" moves this <{element.TagName}> ahead of the page's natural keyboard order (WCAG 2.4.3). Use tabindex=\"0\" and order the markup instead.");
            }
        }
    }
}
