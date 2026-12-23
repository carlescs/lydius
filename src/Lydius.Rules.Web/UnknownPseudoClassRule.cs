using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>:hoover</c>: browsers ignore the whole rule. Vendor prefixes are left out.
/// </summary>
[LydiusRule(
    "css/unknown-pseudo-class",
    FindingKind.Sast,
    "Pseudo-class that CSS does not have",
    Severity.Medium,
    ":hoover: browsers ignore the whole rule. Vendor prefixes are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4659",
    Group = "Reliability")]
public sealed class UnknownPseudoClassRule() : CssNodeRule("class_name")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Parent?.Kind == "pseudo_class_selector" && node.Text is { Length: > 0 } name && char.IsAsciiLetter(name[0]) && !CssNames.PseudoClasses.Contains(name) && name.ToLowerInvariant() is not ("before" or "after" or "first-letter" or "first-line" or "global" or "local" or "export" or "import" or "deep" or "slotted" or "v-deep" or "v-global" or "v-slotted" or "horizontal" or "vertical" or "decrement" or "increment" or "start" or "end" or "double-button" or "single-button" or "no-button" or "corner-present" or "window-inactive") && !node.Ancestors().Any(a => a.IsError) && Css.IsPlain(node.Tree) ? At(node, $"Browsers do not know :{name}, so they ignore the whole rule.") : null;
}
