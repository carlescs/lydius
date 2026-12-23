using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Date()</c> gives a text, not a date; <c>Map()</c> and <c>Set()</c> throw; <c>Array(3)</c> works, but hides that
/// it makes something.
/// </summary>
[LydiusRule(
    "typescript/builtin-without-new",
    FindingKind.Sast,
    "Built-in class called without new",
    Severity.Low,
    "Date() gives a text, not a date; Map() and Set() throw; Array(3) works, but hides that it makes something.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7723",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class BuiltinWithoutNewRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("function") is { Kind: "identifier", Text: "Array" or "Date" or "Map" or "Set" or "WeakMap" or "WeakSet" or "WeakRef" or "Promise" or "Proxy" or "ArrayBuffer" or "DataView" or "Uint8Array" or "Int8Array" or "Uint16Array" or "Int16Array" or "Uint32Array" or "Int32Array" or "Float32Array" or "Float64Array" } name && Ts.Declared(node.Tree, name.Text).Count == 0 && !IsImported(node.Tree, name.Text) && !(name.Text == "Date" && node.Parent?.Kind == "template_substitution"))
        {
            return At(node, name.Text == "Date" ? "This gives a text, not a date. Write new Date()." : $"Write new {name.Text}(…).");
        }

        return null;
    }

    private static bool IsImported(TsSyntaxTree tree, string name) => tree.Nodes("import_specifier").Any(s => (s.Field("alias") ?? s.Field("name"))?.Text == name)
        || tree.Nodes("function_declaration", "class_declaration").Any(f => f.Field("name")?.Text == name);
}
