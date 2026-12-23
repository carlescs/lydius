using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Old names of <c>trimStart</c> and <c>trimEnd</c>: in Arabic and Hebrew the start is on the right.
/// </summary>
[LydiusRule(
    "typescript/trim-left-right",
    FindingKind.Sast,
    "trimLeft or trimRight",
    Severity.Info,
    "Old names of trimStart and trimEnd: in Arabic and Hebrew the start is on the right.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7783",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class TrimLeftRightRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is ("trimLeft" or "trimRight") and var name && Ts.Args(node).Count == 0)
        {
            return At(node, $"Use {(name == "trimLeft" ? "trimStart" : "trimEnd")}.");
        }

        return null;
    }
}
