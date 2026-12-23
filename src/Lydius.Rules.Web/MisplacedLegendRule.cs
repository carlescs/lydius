using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;legend&gt;</c> that is not directly in a <c>&lt;fieldset&gt;</c>: it names nothing.
/// </summary>
[LydiusRule(
    "html/misplaced-legend",
    FindingKind.Sast,
    "Legend outside a fieldset",
    Severity.Low,
    "<legend> that is not directly in a <fieldset>: it names nothing.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-8732",
    Group = "Accessibility")]
public sealed class MisplacedLegendRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "legend" && Html.Parent(element) is { } parent && Html.IsStandard(parent) && parent.TagName is not ("fieldset" or "optgroup") ? At(element.Tag, "It names nothing here. Put it directly in the <fieldset>.") : null;
}
