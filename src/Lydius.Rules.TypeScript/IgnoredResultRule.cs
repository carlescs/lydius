using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Calls of string, array, <c>Math</c> and <c>Object</c> functions that change nothing, as statements of their own:
/// <c>text.trim();</c>.
/// </summary>
[LydiusRule(
    "typescript/ignored-result",
    FindingKind.Sast,
    "Result of a pure method ignored",
    Severity.Medium,
    "Calls of string, array, Math and Object functions that change nothing, as statements of their own: text.trim();.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2201",
    Group = "Reliability")]
public sealed class IgnoredResultRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "expression_statement" } && node.Field("function") is { Kind: "member_expression" } callee && (Methods.Contains(callee.Field("property")!.Text) && callee.Field("object") is { Kind: not "this" }
            && !(callee.Field("property")!.Text is "concat" && Ts.Args(node).Count == 0) || callee.Field("object") is { Text: "Math" } || callee.Text is "Object.keys" or "Object.values" or "Object.entries" or "Array.isArray" or "Array.from") && !Ts.IsInTest(node)
            ? At(node, $"{callee.Field("property")!.Text} changes nothing: it returns the result, which is dropped here. Use it, or remove the call.")
            : null;

    private static readonly HashSet<string> Methods = new(StringComparer.Ordinal)
    {
        "trim", "trimStart", "trimEnd", "toUpperCase", "toLowerCase", "padStart", "padEnd", "charAt", "charCodeAt", "codePointAt", "substring", "substr", "startsWith", "endsWith", "localeCompare", "toFixed", "concat", "replaceAll",
        "toSorted", "toReversed", "toSpliced", "flatMap", "toISOString", "getTime",
    };
}
