using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// A property directly in the file, or in an <c>@media</c> that is not in a rule: browsers ignore it.
/// </summary>
[LydiusRule(
    "css/misplaced-declaration",
    FindingKind.Sast,
    "Declaration outside a rule",
    Severity.High,
    "A property directly in the file, or in an @media that is not in a rule: browsers ignore it.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8767",
    Group = "Reliability")]
public sealed class MisplacedDeclarationRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        (node.Parent?.Kind == "stylesheet" || Css.Owner(node) is { Kind: "media_statement" or "supports_statement" } owner && !owner.Ancestors().Any(a => a.Kind is "rule_set" or "at_rule")) && !node.Ancestors().Any(a => a.IsError) && Css.IsPlain(node.Tree) && Css.Property(node).Length > 0 && !node.Text.StartsWith('@') ? At(node, "This is in no rule, so browsers ignore it. Put it in one, such as :root.") : null;
}
