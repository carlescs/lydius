using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Tables of data without a <c>&lt;th&gt;</c> (WCAG 1.3.1).
/// </summary>
[LydiusRule(
    "html/table-without-headers",
    FindingKind.Sast,
    "Table without headers",
    Severity.Low,
    "Tables of data without a <th> (WCAG 1.3.1).",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5256",
    Group = "Accessibility")]
public sealed class TableWithoutHeadersRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "table" && Html.Role(element) is "" or "table" or "grid" && !Accessibility.IsHidden(element) && element.Descendants().ToList() is var inside && inside.Exists(e => e.TagName == "td") && !inside.Exists(e => e.TagName is "th" or "table" || Html.Role(e) is "columnheader" or "rowheader" || e.Attribute("mat-header-cell") is not null || !Html.IsStandard(e) && e.Ancestors().FirstOrDefault()?.TagName is "table" or "thead" or "tr") && inside.Count(e => e.TagName == "tr") > 1 ? At(element.Tag, "Screen readers cannot say what a cell is about. Use <th> for the headers, or role=\"presentation\" for layout.") : null;
}
