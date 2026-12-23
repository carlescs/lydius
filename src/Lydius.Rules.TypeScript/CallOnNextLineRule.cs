using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Arguments or an index on the line after the function: without a semicolon, two statements become one.
/// </summary>
[LydiusRule(
    "typescript/call-on-next-line",
    FindingKind.Sast,
    "Call or index that starts on a new line",
    Severity.Medium,
    "Arguments or an index on the line after the function: without a semicolon, two statements become one.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1472",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class CallOnNextLineRule() : TypeScriptNodeRule("call_expression", "subscript_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("function") ?? node.Field("object")) is { } callee && callee.Kind is not ("call_expression" or "function_expression") && (node.Field("arguments") is { Kind: "arguments" } arguments ? arguments.StartIndex : node.Kind == "subscript_expression" ? node.Tree.Text.IndexOf('[', callee.EndIndex) : -1) is >= 0 and var start
            && node.Field("type_arguments") is null && node.Tree.Text.AsSpan(callee.EndIndex, start - callee.EndIndex).Contains('\n') && node.Field("optional_chain") is null
            ? At(node, "This belongs to the line before. If that was not meant, end that line with a semicolon.")
            : null;
}
