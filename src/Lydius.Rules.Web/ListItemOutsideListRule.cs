using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;li&gt;</c> that is not directly in <c>&lt;ul&gt;</c>, <c>&lt;ol&gt;</c> or <c>&lt;menu&gt;</c>, and
/// <c>&lt;dt&gt;</c> and <c>&lt;dd&gt;</c> not in <c>&lt;dl&gt;</c>.
/// </summary>
[LydiusRule(
    "html/list-item-outside-list",
    FindingKind.Sast,
    "List item outside a list",
    Severity.Low,
    "<li> that is not directly in <ul>, <ol> or <menu>, and <dt> and <dd> not in <dl>.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/HTML/Element/li",
    Group = "Accessibility")]
public sealed class ListItemOutsideListRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element)
    {
        if (Html.Parent(element) is { } parent && Html.IsStandard(parent) && (element.TagName == "li" && parent.TagName is not ("ul" or "ol" or "menu" or "li" or "dir") && Html.Role(parent) != "list" || element.TagName is "dt" or "dd" && parent.TagName is not ("dl" or "div" or "dt" or "dd")) && !parent.Has("innerHTML"))
        {
            return At(element.Tag, element.TagName == "li" ? "Screen readers do not announce a list. Put it in <ul> or <ol>." : "Screen readers do not announce a list. Put it in <dl>.");
        }

        return null;
    }
}
