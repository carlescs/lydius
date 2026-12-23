using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;object&gt;</c> without text or elements for when it cannot be shown.
/// </summary>
[LydiusRule(
    "typescript/object-without-content",
    FindingKind.Sast,
    "object without other content",
    Severity.Low,
    "JSX <object> without text or elements for when it cannot be shown.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5264",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class ObjectWithoutContentRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "object" && !Jsx.HasContent(node) && !Jsx.IsHidden(node) ? At(node, "Nothing appears when the browser cannot show it. Put a text or link inside.") : null;
}
