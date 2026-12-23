using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>autocomplete="e-mail"</c> (WCAG 1.3.5).
/// </summary>
[LydiusRule(
    "html/invalid-autocomplete",
    FindingKind.Sast,
    "autocomplete with a value that browsers do not know",
    Severity.Low,
    "autocomplete=\"e-mail\" (WCAG 1.3.5).",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6840",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InvalidAutocompleteRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "input" or "select" or "textarea" or "form" && element.Value("autocomplete") is { Length: > 0 } value && !Html.IsDynamic(value) && !Aria.IsAutocomplete(value) && value.ToLowerInvariant() is not ("nope" or "false" or "chrome-off") ? At(element.Attribute("autocomplete")!.Node, $"Browsers do not know {value}. See the list in the HTML standard.") : null;
}
