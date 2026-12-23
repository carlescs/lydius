using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>@property</c> names without <c>--</c>, <c>@layer</c> blocks with several names, and <c>@keyframes</c> without a
/// name.
/// </summary>
[LydiusRule(
    "css/invalid-at-rule-prelude",
    FindingKind.Sast,
    "At-rule with a name it cannot have",
    Severity.Medium,
    "@property names without --, @layer blocks with several names, and @keyframes without a name.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8777",
    Group = "Reliability")]
public sealed class InvalidAtRulePreludeRule() : CssNodeRule("at_rule", "keyframes_statement")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Css.AtRule(node) switch
        {
            "property" when !Css.Prelude(node).StartsWith("--", StringComparison.Ordinal) => At(node, "The name of a custom property starts with --."),
            "layer" when Css.Prelude(node).Contains(',', StringComparison.Ordinal) && node.NamedChildren.Any(c => c.Kind == "block") => At(node, "A @layer with a block takes one name."),
            "keyframes" when Css.Prelude(node).Length == 0 => At(node, "Nothing can use an animation without a name."),
            _ => null,
        };
}
