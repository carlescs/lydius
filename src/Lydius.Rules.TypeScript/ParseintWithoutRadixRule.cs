using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>parseInt(text)</c>: a text that starts with <c>0x</c> is read as hexadecimal.
/// </summary>
[LydiusRule(
    "typescript/parseint-without-radix",
    FindingKind.Sast,
    "parseInt without a radix",
    Severity.Info,
    "parseInt(text): a text that starts with 0x is read as hexadecimal.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2427",
    Group = "Reliability",
    EnabledByDefault = false)]
public sealed class ParseintWithoutRadixRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "parseInt" or "Number.parseInt" && Ts.Args(node).Count == 1 ? At(node, "Pass 10, so 0x… is not read as hexadecimal.") : null;
}
