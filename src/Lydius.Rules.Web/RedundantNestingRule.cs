using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&amp; { … }</c> in a rule, which adds nothing.
/// </summary>
[LydiusRule(
    "css/redundant-nesting",
    FindingKind.Sast,
    "Nested rule for the same elements",
    Severity.Info,
    "& { … } in a rule, which adds nothing.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8769",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantNestingRule() : CssNodeRule("rule_set")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.Selectors(node) == "&" && node.Parent?.Parent?.Kind == "rule_set" ? At(node, "This is the rule itself. Move the declarations out of it.") : null;
}
