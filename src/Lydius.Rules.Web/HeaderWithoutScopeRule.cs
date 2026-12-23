using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;th&gt;</c> without <c>scope</c> or <c>id</c>: in larger tables it does not say whether it is for the row or
/// the column.
/// </summary>
[LydiusRule(
    "html/header-without-scope",
    FindingKind.Sast,
    "Table header without a scope",
    Severity.Info,
    "<th> without scope or id: in larger tables it does not say whether it is for the row or the column.",
    HelpUri = "https://www.w3.org/WAI/tutorials/tables/",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class HeaderWithoutScopeRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "th" && !element.Has("scope") && !element.Has("id") ? At(element.Tag, "Say what it is for: scope=\"col\" or scope=\"row\".") : null;
}
