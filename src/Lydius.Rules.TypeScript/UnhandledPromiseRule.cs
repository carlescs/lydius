using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Calls of an <c>async</c> function of the same file inside another <c>async</c> function, without <c>await</c>,
/// <c>return</c>, <c>void</c> or <c>catch</c>: its errors are lost.
/// </summary>
[LydiusRule(
    "typescript/unhandled-promise",
    FindingKind.Sast,
    "Promise nobody waits for",
    Severity.Medium,
    "Calls of an async function of the same file inside another async function, without await, return, void or catch: its errors are lost.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9383",
    Group = "Reliability")]
public sealed class UnhandledPromiseRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Parent is not { Kind: "expression_statement" } || Calls.EnclosingFunction(node) is not { } caller || !Ts.IsAsync(caller))
        {
            return null;
        }

        var callee = node.Field("function");
        var name = Name(callee);
        if (name is null)
        {
            return null;
        }

        var declared = callee!.Kind == "identifier"
            ? node.Tree.Nodes("function_declaration", "variable_declarator").Where(d => d.Field("name")?.Text == name).Select(d => d.Kind == "function_declaration" ? d : d.Field("value")).ToList()
            : [.. (node.Ancestors().FirstOrDefault(a => a.Kind == "class_body")?.NamedChildren ?? []).Where(m => m.Kind == "method_definition" && m.Field("name")?.Text == name)];
        return declared is [{ } function] && Calls.IsFunction(function) && Ts.IsAsync(function) ? At(node, $"{name} is async, and nothing waits for it: its errors are lost. Await it, or write void to say it is on purpose.") : null;
    }

    /// <summary>The name in <c>name()</c> or <c>this.name()</c>.</summary>
    private static string? Name(TsNode? callee)
    {
        if (callee?.Kind == "identifier")
        {
            return callee.Text;
        }

        return callee is { Kind: "member_expression" } && callee.Field("object")?.Kind == "this" ? callee.Field("property")?.Text : null;
    }
}
