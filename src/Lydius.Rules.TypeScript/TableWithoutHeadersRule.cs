using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX tables with cells but no <c>&lt;th&gt;</c> (layout tables with <c>role="presentation"</c> are left out).
/// </summary>
[LydiusRule(
    "typescript/table-without-headers",
    FindingKind.Sast,
    "Table without headers",
    Severity.Low,
    "JSX tables with cells but no <th> (layout tables with role=\"presentation\" are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5256",
    Group = "Accessibility")]
public sealed class TableWithoutHeadersRule() : TypeScriptNodeRule("jsx_opening_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "table" && !Jsx.IsHidden(node) && !Jsx.HasSpread(node) && Jsx.Inside(node).ToList() is { } inside && inside.Exists(e => Jsx.Tag(e) == "td") && !inside.Exists(e => Jsx.Tag(e) == "th" || !Jsx.IsHtml(e) || Jsx.Value(e, "role") is "columnheader" or "rowheader") ? At(node, "Screen readers cannot say what a cell is about. Add th elements.") : null;
}
