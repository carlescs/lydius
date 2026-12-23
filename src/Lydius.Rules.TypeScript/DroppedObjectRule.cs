using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Date();</c>, <c>new Map();</c>, <c>new Promise(…)</c>… as a statement for built-in types whose constructor
/// does nothing else.
/// </summary>
[LydiusRule(
    "typescript/dropped-object",
    FindingKind.Sast,
    "Object created and dropped",
    Severity.Low,
    "new Date();, new Map();, new Promise(…)… as a statement for built-in types whose constructor does nothing else.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1848",
    Group = "Reliability")]
public sealed class DroppedObjectRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "expression_statement" } && node.Field("constructor") is { Kind: "identifier" } type && Types.Contains(type.Text) && !Ts.IsInTest(node) ? At(node, $"Nothing uses this {type.Text}. Keep it, or remove it.") : null;

    private static readonly HashSet<string> Types = new(StringComparer.Ordinal) { "Date", "Map", "Set", "WeakMap", "WeakSet", "Array", "Object", "String", "Number", "Boolean", "Uint8Array", "ArrayBuffer", "Headers", "FormData", "URLSearchParams" };
}
