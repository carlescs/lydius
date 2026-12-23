using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>headers="a"</c> on a cell without an element with that id in the table.
/// </summary>
[LydiusRule(
    "html/missing-header-reference",
    FindingKind.Sast,
    "Cell that refers to a header that is not there",
    Severity.Medium,
    "headers=\"a\" on a cell without an element with that id in the table.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5260",
    Group = "Accessibility")]
public sealed class MissingHeaderReferenceRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "td" or "th" && element.Value("headers") is { Length: > 0 } headers && !Html.IsDynamic(headers) && element.Ancestors().FirstOrDefault(a => a.TagName == "table") is { } table && !table.Descendants().Any(e => e.IsBound("id") || Html.IsDynamic(e.Value("id"))) && table.Descendants().Select(e => e.Value("id")).ToHashSet() is var ids && headers.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(h => !ids.Contains(h)) is { } missing ? At(element.Tag, $"The table has no header with the id {missing}.") : null;
}
