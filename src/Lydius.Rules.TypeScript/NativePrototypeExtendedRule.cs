using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Assignments to <c>Array.prototype</c>, <c>String.prototype</c>… and <c>Object.defineProperty</c> on them: other
/// code sees them too.
/// </summary>
[LydiusRule(
    "typescript/native-prototype-extended",
    FindingKind.Sast,
    "Method added to a built-in type",
    Severity.Medium,
    "Assignments to Array.prototype, String.prototype… and Object.defineProperty on them: other code sees them too.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6643",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NativePrototypeExtendedRule() : TypeScriptNodeRule("assignment_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Target(node) is { } target
            && target.Text is "Array.prototype" or "String.prototype" or "Object.prototype" or "Number.prototype" or "Function.prototype" or "Date.prototype" or "Promise.prototype" or "RegExp.prototype" or "Map.prototype" or "Set.prototype" or "Boolean.prototype" && !node.Tree.Nodes("variable_declarator", "function_declaration", "class_declaration").Any(d => d.Field("name")?.Text == target.Text[..^10]))
        {
            return At(node, "All code on the page gets this, and a later version of the language may define it differently. Use a function.");
        }

        return null;
    }

    /// <summary>The object that an assignment or <c>Object.defineProperty</c> adds a member to.</summary>
    private static TsNode? Target(TsNode node)
    {
        if (node.Kind == "assignment_expression")
        {
            return node.Field("left") is { Kind: "member_expression" } left && node.Ancestors().All(a => a.Kind != "if_statement") ? left.Field("object") : null;
        }

        return Ts.Callee(node) is "Object.defineProperty" or "Object.defineProperties" ? Ts.Args(node).FirstOrDefault() : null;
    }
}
