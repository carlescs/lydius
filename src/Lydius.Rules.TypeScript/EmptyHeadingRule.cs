using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;h1&gt;</c> to <c>&lt;h6&gt;</c> without content.
/// </summary>
[LydiusRule(
    "typescript/empty-heading",
    FindingKind.Sast,
    "Heading without text",
    Severity.Low,
    "JSX <h1> to <h6> without content.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6850",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class EmptyHeadingRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) is "h1" or "h2" or "h3" or "h4" or "h5" or "h6" && !Jsx.HasContent(node) && !Jsx.IsHidden(node) ? At(node, "People who jump from heading to heading land on nothing. Fill it, or remove it.") : null;
}
