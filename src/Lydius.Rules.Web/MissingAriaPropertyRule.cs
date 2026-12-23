using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>role="checkbox"</c> without <c>aria-checked</c>, <c>role="slider"</c> without <c>aria-valuenow</c>.
/// </summary>
[LydiusRule(
    "html/missing-aria-property",
    FindingKind.Sast,
    "Role without the attributes it needs",
    Severity.Low,
    "role=\"checkbox\" without aria-checked, role=\"slider\" without aria-valuenow.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6807",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MissingAriaPropertyRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.Role(element) is { Length: > 0 } role && element.TagName is not "input" && !(element.TagName is ['h', >= '1' and <= '6'] && role == "heading") && Aria.RequiredAttributes(role).FirstOrDefault(a => !element.Has(a)) is { } missing ? At(element.Tag, $"The role {role} needs {missing}.") : null;
}
