using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>autofocus</c>: screen readers skip all that comes before it. In a <c>&lt;dialog&gt;</c> it is fine.
/// </summary>
[LydiusRule(
    "html/autofocus",
    FindingKind.Sast,
    "Focus taken when the page opens",
    Severity.Info,
    "autofocus: screen readers skip all that comes before it. In a <dialog> it is fine.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-9379",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AutofocusRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Attribute("autofocus") is { } attribute && !element.Ancestors().Any(a => a.TagName == "dialog" || Html.Role(a) is "dialog" or "alertdialog") ? At(attribute.Node, "Screen readers skip all that comes before it. Remove it.") : null;
}
