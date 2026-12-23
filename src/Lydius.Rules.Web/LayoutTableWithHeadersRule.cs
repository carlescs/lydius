using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Tables with <c>role="presentation"</c> that have <c>&lt;th&gt;</c>, <c>&lt;caption&gt;</c> or <c>summary</c>.
/// </summary>
[LydiusRule(
    "html/layout-table-with-headers",
    FindingKind.Sast,
    "Layout table with headers",
    Severity.Low,
    "Tables with role=\"presentation\" that have <th>, <caption> or summary.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5258",
    Group = "Accessibility")]
public sealed class LayoutTableWithHeadersRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "table" && Html.Role(element) is "presentation" or "none" && (element.Has("summary") || element.Descendants().Any(e => e.TagName is "th" or "caption" && e.Ancestors().First(a => a.TagName == "table").Node.Equals(element.Node))) ? At(element.Tag, "It says that it is for layout, but has the marks of data. Remove one of the two.") : null;
}
