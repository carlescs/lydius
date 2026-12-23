using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>list.reduce(callback)</c>: it throws when the list is empty.
/// </summary>
[LydiusRule(
    "typescript/reduce-without-start",
    FindingKind.Sast,
    "reduce without an initial value",
    Severity.Low,
    "list.reduce(callback): it throws when the list is empty.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6959",
    Group = "Reliability",
    EnabledByDefault = false)]
public sealed class ReduceWithoutStartRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "reduce" or "reduceRight" && Ts.Args(node) is [var callback] && Calls.IsFunction(callback) ? At(node, "This throws when the list is empty. Pass a start value.") : null;
}
