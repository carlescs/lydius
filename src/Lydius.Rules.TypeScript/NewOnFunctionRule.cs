using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Symbol()</c>, <c>new BigInt()</c>, <c>new Math()</c>… throw a TypeError.
/// </summary>
[LydiusRule(
    "typescript/new-on-function",
    FindingKind.Sast,
    "new on something that is not a constructor",
    Severity.High,
    "new Symbol(), new BigInt(), new Math()… throw a TypeError.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3834",
    Group = "Reliability")]
public sealed class NewOnFunctionRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("constructor") is { Text: "Symbol" or "BigInt" or "Math" or "JSON" or "Reflect" or "Atomics" or "Intl" or "parseInt" or "parseFloat" } callee ? At(node, $"{callee.Text} is not a constructor, so this throws. Leave new out.") : null;
}
