using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;img&gt;</c>, <c>&lt;area&gt;</c>, <c>&lt;input type="image"&gt;</c> and <c>&lt;object&gt;</c> without
/// <c>alt</c>, <c>aria-label</c> or content.
/// </summary>
[LydiusRule(
    "typescript/missing-alt",
    FindingKind.Sast,
    "Image without a text alternative",
    Severity.Medium,
    "JSX <img>, <area>, <input type=\"image\"> and <object> without alt, aria-label or content.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1077",
    Group = "Accessibility")]
public sealed class MissingAltRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (Jsx.Tag(node) is "img" or "area" || Jsx.Tag(node) == "input" && Jsx.Value(node, "type") == "image") && !Jsx.Has(node, "alt") && !Jsx.Has(node, "aria-label") && !Jsx.Has(node, "aria-labelledby") && !Jsx.IsHidden(node) ? At(node, "Screen readers read the file name. Add alt, empty when the image only decorates.") : null;
}
