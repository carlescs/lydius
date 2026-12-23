using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;a href="#"&gt;</c>: a link that only runs code is a button.
/// </summary>
[LydiusRule(
    "html/link-as-button",
    FindingKind.Sast,
    "Link that goes nowhere",
    Severity.Low,
    "<a href=\"#\">: a link that only runs code is a button.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6844",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class LinkAsButtonRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "a" && element.Value("href") is { } href && href == "#" && Html.Role(element) is not "button" && !element.IsBound("href") ? At(element.Tag, "It goes nowhere. Use a <button>, or link to a page.") : null;
}
