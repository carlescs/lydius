using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>alt="Photo of a cat"</c>: screen readers already say that it is an image.
/// </summary>
[LydiusRule(
    "html/redundant-alt",
    FindingKind.Sast,
    "Alternative text that says it is an image",
    Severity.Info,
    "alt=\"Photo of a cat\": screen readers already say that it is an image.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6851",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed partial class RedundantAltRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "img" && element.Value("alt") is { } alt && !Html.IsDynamic(alt) && Words().IsMatch(alt) ? At(element.Attribute("alt")!.Node, "Screen readers already say that it is an image. Say what is on it.") : null;

    [GeneratedRegex(@"\b(?:image|photo|picture)\s+of\b|^(?:image|photo|picture)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Words();
}
