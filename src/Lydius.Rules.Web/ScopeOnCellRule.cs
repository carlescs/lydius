using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>scope</c> only means something on <c>&lt;th&gt;</c>.
/// </summary>
[LydiusRule(
    "html/scope-on-cell",
    FindingKind.Sast,
    "scope on another element than th",
    Severity.Info,
    "scope only means something on <th>.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-9380",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class ScopeOnCellRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName != "th" && Html.IsStandard(element) && element.Attribute("scope") is { Value: "row" or "col" or "rowgroup" or "colgroup" } attribute ? At(attribute.Node, "It only means something on <th>. Use <th>, or remove it.") : null;
}
