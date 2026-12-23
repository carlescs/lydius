using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;a&gt;</c> without text, an image or a label.
/// </summary>
[LydiusRule(
    "typescript/missing-link-name",
    FindingKind.Sast,
    "Link without content",
    Severity.Medium,
    "JSX <a> without text, an image or a label.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6827",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MissingLinkNameRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "a" && !Jsx.HasContent(node) && !Jsx.IsHidden(node) ? At(node, "Screen readers read the address. Add a text, or aria-label.") : null;
}
