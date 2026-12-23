using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Assignments to <c>Object</c>, <c>Array</c>, <c>JSON</c>, <c>Promise</c> and other globals.
/// </summary>
[LydiusRule(
    "typescript/builtin-overwritten",
    FindingKind.Sast,
    "Built-in object overwritten",
    Severity.High,
    "Assignments to Object, Array, JSON, Promise and other globals.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2424",
    Group = "Reliability")]
public sealed class BuiltinOverwrittenRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "identifier" } name && Names.Contains(name.Text) && Ts.Count(node.Tree, name.Text) is var count && !node.Tree.Imports.ContainsKey(name.Text) && count > 0
            && !node.Tree.Nodes("variable_declarator").Any(d => d.Field("name")?.Text == name.Text) ? At(node, $"All code that runs later gets this instead of the real {name.Text}. Use a name of its own.") : null;

    private static readonly HashSet<string> Names = new(StringComparer.Ordinal) { "Object", "Array", "String", "Number", "Boolean", "Function", "Symbol", "Date", "Math", "JSON", "RegExp", "Error", "Promise", "Map", "Set", "Proxy", "Reflect", "Intl", "parseInt", "parseFloat", "isNaN" };
}
