using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages with two or more <c>&lt;nav&gt;</c> (or <c>&lt;aside&gt;</c>) elements, some without <c>aria-label</c>:
/// screen readers list them all alike.
/// </summary>
[LydiusRule(
    "html/unnamed-landmark",
    FindingKind.Sast,
    "Several navigations without a name",
    Severity.Info,
    "Pages with two or more <nav> (or <aside>) elements, some without aria-label: screen readers list them all alike.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5255",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class UnnamedLandmarkRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "nav" or "aside" && !Accessibility.HasNamingAttribute(element) && !Accessibility.IsHidden(element) && !Html.IsTemplate(element.Node.Tree) && element.Node.Tree.Elements().Count(e => e.TagName == element.TagName && !Accessibility.IsHidden(e)) > 1 ? At(element.Tag, $"The page has several <{element.TagName}>. Say with aria-label what this one is for.") : null;
}
