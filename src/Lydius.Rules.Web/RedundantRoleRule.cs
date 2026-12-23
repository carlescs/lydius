using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;button role="button"&gt;</c> and <c>&lt;nav role="navigation"&gt;</c>.
/// </summary>
[LydiusRule(
    "html/redundant-role",
    FindingKind.Sast,
    "Role that the element already has",
    Severity.Info,
    "<button role=\"button\"> and <nav role=\"navigation\">.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6822",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class RedundantRoleRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.Role(element) is { Length: > 0 } role && element.TagName is not ("ul" or "ol" or "li") && Aria.ImplicitRole(element.TagName) == role ? At(element.Attribute("role")!.Node, $"A <{element.TagName}> already has this role. Remove it.") : null;
}
