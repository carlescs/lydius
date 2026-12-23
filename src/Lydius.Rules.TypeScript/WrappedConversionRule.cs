using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.filter(b =&gt; Boolean(b))</c>, where <c>a.filter(Boolean)</c> says it.
/// </summary>
[LydiusRule(
    "typescript/wrapped-conversion",
    FindingKind.Sast,
    "Function around a conversion",
    Severity.Info,
    "a.filter(b => Boolean(b)), where a.filter(Boolean) says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7770",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class WrappedConversionRule() : TypeScriptNodeRule("arrow_function")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Parameters(node) is [var parameter] && Ts.ParameterName(parameter) is { } name && node.Parent?.Kind == "arguments" && node.Field("body") is { Kind: "call_expression" } call && Ts.Callee(call) is ("Boolean" or "String" or "Number" or "BigInt") and var type && Ts.Args(call) is [{ } value] && value.Text == name ? At(node, $"Pass {type} itself.") : null;
}
