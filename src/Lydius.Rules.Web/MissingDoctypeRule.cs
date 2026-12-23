using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages without <c>&lt;!DOCTYPE html&gt;</c>: browsers then imitate those of the nineties (quirks mode).
/// </summary>
[LydiusRule(
    "html/missing-doctype",
    FindingKind.Sast,
    "Page without a doctype",
    Severity.Medium,
    "Pages without <!DOCTYPE html>: browsers then imitate those of the nineties (quirks mode).",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Glossary/Doctype",
    Group = "Reliability")]
public sealed partial class MissingDoctypeRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "html" && !Doctype().IsMatch(element.Node.Tree.Text[..element.Node.StartIndex]) && !Html.IsDynamic(element.Node.Tree.Text[..element.Node.StartIndex]) ? At(element.Tag, "Browsers fall back to quirks mode. Start with <!DOCTYPE html>.") : null;

    [GeneratedRegex(@"<!doctype", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Doctype();
}
