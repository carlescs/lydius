using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;Type&gt;value</c>, which does not work in TSX files and looks like JSX; and assertions of object literals.
/// </summary>
[LydiusRule(
    "typescript/angle-bracket-cast",
    FindingKind.Sast,
    "Type assertion with angle brackets",
    Severity.Info,
    "<Type>value, which does not work in TSX files and looks like JSX; and assertions of object literals.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4137",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class AngleBracketCastRule() : TypeScriptNodeRule("type_assertion")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        At(node, "Write value as Type.");
}
