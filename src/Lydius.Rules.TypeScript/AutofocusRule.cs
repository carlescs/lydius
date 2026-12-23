using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX elements that take the focus when they appear.
/// </summary>
[LydiusRule(
    "typescript/autofocus",
    FindingKind.Sast,
    "autoFocus",
    Severity.Info,
    "JSX elements that take the focus when they appear.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9379",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AutofocusRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text == "autoFocus" && node.Parent is { } element && Jsx.IsHtml(element) && Jsx.Value(element, "autoFocus") != "false" && !Jsx.Around(element).Any(e => Jsx.Tag(e) == "dialog" || Jsx.Tag(e).Contains("Dialog", StringComparison.Ordinal) || Jsx.Tag(e).Contains("Modal", StringComparison.Ordinal)) ? At(node, "Screen reader users miss what comes before it. Leave the focus where it is.") : null;
}
