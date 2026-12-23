using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&amp;</c> in a rule that is in no other: it stands for <c>:scope</c>, seldom what is meant.
/// </summary>
[LydiusRule(
    "css/nesting-without-parent",
    FindingKind.Sast,
    "& outside a nested rule",
    Severity.Medium,
    "& in a rule that is in no other: it stands for :scope, seldom what is meant.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8776",
    Group = "Reliability")]
public sealed class NestingWithoutParentRule() : CssNodeRule("nesting_selector")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.IsPlain(node.Tree) && !node.Ancestors().Any(a => a.IsError) && node.Ancestors().Count(a => a.Kind == "rule_set") == 1 && !node.Ancestors().Any(a => Css.AtRule(a) is not ("" or "layer" or "container" or "media" or "supports")) ? At(node, "There is no parent rule for & here. Nest this rule, or write the selector.") : null;
}
