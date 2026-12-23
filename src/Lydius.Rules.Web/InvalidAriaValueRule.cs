using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>aria-hidden="yes"</c> and <c>aria-level="two"</c>.
/// </summary>
[LydiusRule(
    "html/invalid-aria-value",
    FindingKind.Sast,
    "ARIA attribute with a wrong value",
    Severity.Low,
    "aria-hidden=\"yes\" and aria-level=\"two\".",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6793",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InvalidAriaValueRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element)
    {
        if (element.Attributes.FirstOrDefault(a => a.Name.StartsWith("aria-", StringComparison.OrdinalIgnoreCase) && a.Value is { } value && !Html.IsDynamic(value) && Aria.IsAttribute(a.Name) && !Aria.IsValue(a.Name, value)) is { } attribute)
        {
            return At(attribute.Node, $"{attribute.Name} has no value {(attribute.Value!.Length == 0 ? "\"\"" : attribute.Value)}, so screen readers ignore it.");
        }

        return null;
    }
}
