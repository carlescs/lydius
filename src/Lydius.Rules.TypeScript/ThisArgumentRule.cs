using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>array.map(function (a) {…}, this)</c>: an arrow function already keeps <c>this</c>.
/// </summary>
[LydiusRule(
    "typescript/this-argument",
    FindingKind.Sast,
    "this passed to an array method",
    Severity.Info,
    "array.map(function (a) {…}, this): an arrow function already keeps this.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7729",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class ThisArgumentRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is "map" or "forEach" or "filter" or "some" or "every" or "find" or "findIndex" or "findLast" or "findLastIndex" or "flatMap" && Ts.Args(node) is [{ } function, { Kind: "this" } self] && Calls.IsFunction(function))
        {
            return At(self, function.Kind == "arrow_function" ? "Arrow functions ignore this. Remove it." : "Use an arrow function, which keeps this.");
        }

        return null;
    }
}
