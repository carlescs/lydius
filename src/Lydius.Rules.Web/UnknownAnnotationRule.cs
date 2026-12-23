using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>!importnt</c>: browsers ignore the whole declaration.
/// </summary>
[LydiusRule(
    "css/unknown-annotation",
    FindingKind.Sast,
    "Annotation that CSS does not have",
    Severity.Medium,
    "!importnt: browsers ignore the whole declaration.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8757",
    Group = "Reliability")]
public sealed partial class UnknownAnnotationRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Annotation().Match(Css.Blanked(node.Text)) is { Success: true } match && match.Groups[1].Value.ToLowerInvariant() is not ("important" or "default" or "global" or "optional" or "ie") ? At(node, $"Browsers do not know !{match.Groups[1].Value}, so they ignore this declaration.") : null;

    [GeneratedRegex(@"!\s*([A-Za-z][\w-]*)", RegexOptions.CultureInvariant)]
    private static partial Regex Annotation();
}
