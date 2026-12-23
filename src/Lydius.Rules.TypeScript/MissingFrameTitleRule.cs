using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;iframe&gt;</c> without <c>title</c>.
/// </summary>
[LydiusRule(
    "typescript/missing-frame-title",
    FindingKind.Sast,
    "iframe without a title",
    Severity.Low,
    "JSX <iframe> without title.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1090",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MissingFrameTitleRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "iframe" && !Jsx.Has(node, "title") && !Jsx.IsHidden(node) && !Jsx.Has(node, "aria-label") ? At(node, "Screen readers cannot say what is in this frame. Add title.") : null;
}
