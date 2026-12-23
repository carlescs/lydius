using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX elements with a role such as <c>checkbox</c> or <c>slider</c> without <c>aria-checked</c> or
/// <c>aria-valuenow</c>.
/// </summary>
[LydiusRule(
    "typescript/missing-aria-property",
    FindingKind.Sast,
    "Role without the attributes it needs",
    Severity.Low,
    "JSX elements with a role such as checkbox or slider without aria-checked or aria-valuenow.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6807",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MissingAriaPropertyRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Tag(node) != "input" && Jsx.Value(node, "role") is { } role && Aria.RequiredAttributes(role).FirstOrDefault(a => !Jsx.Has(node, a)) is { } missing ? At(node, $"Screen readers cannot say the state of a {role} without {missing}.") : null;
}
