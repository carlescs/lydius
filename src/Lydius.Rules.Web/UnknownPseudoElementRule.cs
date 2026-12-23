using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>::beforr</c>: browsers ignore the whole rule. Vendor prefixes are left out.
/// </summary>
[LydiusRule(
    "css/unknown-pseudo-element",
    FindingKind.Sast,
    "Pseudo-element that CSS does not have",
    Severity.Medium,
    "::beforr: browsers ignore the whole rule. Vendor prefixes are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4660",
    Group = "Reliability")]
public sealed class UnknownPseudoElementRule() : CssNodeRule("pseudo_element_selector")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.NamedChildren.LastOrDefault(c => c.Kind == "tag_name") is { } name && char.IsAsciiLetter(name.Text[0]) && !CssNames.PseudoElements.Contains(name.Text) && name.Text is not ("deep" or "v-deep" or "ng-deep" or "v-global" or "v-slotted") && !node.Ancestors().Any(a => a.IsError) && node.Text.Contains("::", StringComparison.Ordinal) ? At(name, $"Browsers do not know ::{name.Text}, so they ignore the whole rule.") : null;
}
