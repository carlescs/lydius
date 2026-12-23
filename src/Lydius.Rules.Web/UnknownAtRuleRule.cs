using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>@meida</c>: browsers ignore it. At-rules of Tailwind CSS, PostCSS and Sass, and vendor prefixes, are left out.
/// </summary>
[LydiusRule(
    "css/unknown-at-rule",
    FindingKind.Sast,
    "At-rule that CSS does not have",
    Severity.Medium,
    "@meida: browsers ignore it. At-rules of Tailwind CSS, PostCSS and Sass, and vendor prefixes, are left out.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4662",
    Group = "Reliability")]
public sealed class UnknownAtRuleRule() : CssNodeRule("at_rule", "statement")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.AtRule(node) is { Length: > 0 } name && name[0] != '-' && !CssNames.AtRules.Contains(name) ? At(node, $"Browsers do not know @{name}, so they ignore it.") : null;
}
