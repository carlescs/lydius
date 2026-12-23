using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;h2&gt;&lt;/h2&gt;</c>: screen readers announce a heading and nothing else.
/// </summary>
[LydiusRule(
    "html/empty-heading",
    FindingKind.Sast,
    "Heading without a text",
    Severity.Low,
    "<h2></h2>: screen readers announce a heading and nothing else.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6850",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class EmptyHeadingRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is ['h', >= '1' and <= '6'] && !Accessibility.HasContentName(element) && !Accessibility.HasNamingAttribute(element) && !Accessibility.IsHidden(element) && !Html.Children(element).Any(e => !Html.IsStandard(e)) && !element.Attributes.Any(a => a.Name.StartsWith("th:", StringComparison.Ordinal) || a.Name.StartsWith("data-", StringComparison.Ordinal) || a.Name.StartsWith("x-", StringComparison.Ordinal)) && !element.Has("id") ? At(element.Tag, "Screen readers announce a heading and nothing else. Give it a text, or remove it.") : null;
}
