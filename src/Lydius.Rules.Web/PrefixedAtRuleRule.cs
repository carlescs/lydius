using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>@-webkit-keyframes</c> and <c>@-moz-document</c>: current browsers know them without a prefix.
/// </summary>
[LydiusRule(
    "css/prefixed-at-rule",
    FindingKind.Sast,
    "At-rule with a vendor prefix",
    Severity.Info,
    "@-webkit-keyframes and @-moz-document: current browsers know them without a prefix.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8759",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PrefixedAtRuleRule() : CssNodeRule("at_rule", "keyframes_statement")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.AtRule(node) is ['-', ..] and var name && name is not ("-ms-viewport" or "-moz-document") ? At(node, $"Current browsers know @{name[(name.IndexOf('-', 1) + 1)..]} without a prefix. Remove this.") : null;
}
