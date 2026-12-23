using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Buttons and links whose <c>aria-label</c> lacks their visible text: voice control cannot find them (WCAG 2.5.3).
/// </summary>
[LydiusRule(
    "html/label-not-in-name",
    FindingKind.Sast,
    "aria-label without the text that people see",
    Severity.Low,
    "Buttons and links whose aria-label lacks their visible text: voice control cannot find them (WCAG 2.5.3).",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-7927",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class LabelNotInNameRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        (element.TagName == "button" || element.TagName == "a" && element.Has("href")) && element.Value("aria-label") is { Length: > 0 } name && !Html.IsDynamic(name) && element.Node.NamedChildren.All(c => c.Kind is "text" or "start_tag" or "end_tag" or "comment") && Html.Text(element) is { } text && Words(text) is { Length: > 1 } visible && !Html.IsDynamic(text) && !text.Contains('@', StringComparison.Ordinal) && !Words(name).Contains(visible, StringComparison.Ordinal) ? At(element.Attribute("aria-label")!.Node, $"People who say \"click {text}\" get nothing. Start aria-label with the visible text.") : null;

    private static string Words(string text) => string.Join(' ', new string([.. text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ')]).Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
