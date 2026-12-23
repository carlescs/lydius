using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;label&gt;</c> without <c>for</c> and without a field in it, or without a text.
/// </summary>
[LydiusRule(
    "html/label-without-control",
    FindingKind.Sast,
    "Label for nothing",
    Severity.Low,
    "<label> without for and without a field in it, or without a text.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6853",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class LabelWithoutControlRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element)
    {
        if (element.TagName == "label" && !element.Attributes.Any(a => a.Name.Trim('[', ']', ':', '*').ToLowerInvariant() is "for" or "htmlfor" or "attr.for" or "id") && !element.Descendants().Any(e => e.TagName is "input" or "select" or "textarea" or "button" or "meter" or "progress" or "output" || !Html.IsStandard(e)) && !(Html.IsDynamic(Html.Text(element)) && element.Node.Tree.Text.Contains("{%", StringComparison.Ordinal)))
        {
            return At(element.Tag, "It names no field. Add for with the id of the field, or put the field in it.");
        }

        return element.TagName == "label" && element.Has("for") && !Accessibility.HasContentName(element) && !Accessibility.HasNamingAttribute(element) && !Html.IsTemplate(element.Node.Tree) && element.Node.NamedChildren.All(c => c.Kind is "start_tag" or "end_tag") ? At(element.Tag, "The label has no text.") : null;
    }
}
