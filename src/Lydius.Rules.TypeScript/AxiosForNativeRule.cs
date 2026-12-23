using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>axios.all</c> and <c>axios.spread</c>, which Axios itself deprecated for <c>Promise.all</c>.
/// </summary>
[LydiusRule(
    "typescript/axios-for-native",
    FindingKind.Sast,
    "Axios for what JavaScript has",
    Severity.Info,
    "axios.all and axios.spread, which Axios itself deprecated for Promise.all.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9339",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class AxiosForNativeRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Callee(node) is ("axios.all" or "axios.spread") and var callee)
        {
            return At(node, callee == "axios.all" ? "Use Promise.all." : "Use ([a, b]) => ….");
        }

        return null;
    }
}
