using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;h2 role="button"&gt;</c>, which is no heading any more, and <c>&lt;button role="heading"&gt;</c>.
/// </summary>
[LydiusRule(
    "html/interactive-role-on-structure",
    FindingKind.Sast,
    "Role that contradicts the element",
    Severity.Low,
    "<h2 role=\"button\">, which is no heading any more, and <button role=\"heading\">.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6842",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InteractiveRoleOnStructureRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.Role(element) is { Length: > 0 } role && Aria.IsRole(role) && (element.TagName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "main" or "article" or "aside" or "p" or "blockquote" or "form" or "header" or "footer" && Aria.IsInteractiveRole(role)
            || (element.TagName is "button" or "select" or "textarea" || element.TagName == "a" && element.Has("href")) && role is "heading" or "article" or "img" or "list" or "listitem" or "main" or "navigation" or "banner" or "region" or "paragraph" or "table" or "row" or "cell") ? At(element.Attribute("role")!.Node, $"The role {role} hides that this is a <{element.TagName}>. Put one in the other.") : null;
}
