using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>text.indexOf(x) &gt; 0</c> misses a match at the very start.
/// </summary>
[LydiusRule(
    "typescript/index-of-positive",
    FindingKind.Sast,
    "indexOf compared with > 0",
    Severity.Medium,
    "text.indexOf(x) > 0 misses a match at the very start.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2692",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class IndexOfPositiveRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == ">" && node.Field("right") is { Kind: "number", Text: "0" } && node.Field("left") is { Kind: "call_expression" } call && Calls.CalleeName(call) is "indexOf" ? At(node, "A match at the start has index 0 and is missed. Use includes(), or >= 0.") : null;
}
