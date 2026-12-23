using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.findIndex(b =&gt; b === c)</c>, where <c>a.indexOf(c)</c> says it.
/// </summary>
[LydiusRule(
    "typescript/find-index-of-value",
    FindingKind.Sast,
    "findIndex for one value",
    Severity.Info,
    "a.findIndex(b => b === c), where a.indexOf(c) says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7753",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FindIndexOfValueRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is ("findIndex" or "findLastIndex") and var name && Ts.Args(node) is [{ Kind: "arrow_function" } function] && Ts.Parameters(function) is [var parameter] && Ts.ParameterName(parameter) is { } item && function.Field("body") is { Kind: "binary_expression" } equals && Ts.Op(equals) == "===" && equals.Field("left") is { } left && equals.Field("right") is { } right && (left.Text == item) != (right.Text == item) && (left.Text == item ? right : left) is { } other && Ts.IsPure(other) && !other.Descendants("identifier").Any(i => i.Text == item))
        {
            return At(node, $"Use {(name == "findIndex" ? "indexOf" : "lastIndexOf")}({other.Text}).");
        }

        return null;
    }
}
