using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions created in a loop that use a <c>var</c> or <c>let</c> which the loop changes: all of them see its last
/// value.
/// </summary>
[LydiusRule(
    "typescript/function-in-loop",
    FindingKind.Sast,
    "Function in a loop that captures a changing variable",
    Severity.Low,
    "Functions created in a loop that use a var or let which the loop changes: all of them see its last value.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1515",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class FunctionInLoopRule() : TypeScriptNodeRule("arrow_function", "function_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).FirstOrDefault(a => a.Kind is "for_statement" or "for_in_statement" or "while_statement" or "do_statement") is not { } loop || node.Parent is { Kind: "arguments", Parent: { Kind: "call_expression" } call } && Calls.CalleeName(call) is not ("setTimeout" or "setInterval" or "addEventListener" or "on" or "push" or "then" or "once" or "setImmediate" or "requestAnimationFrame") || node.Parent?.Kind == "variable_declarator")
        {
            return null;
        }

        var changed = loop.Descendants("identifier").Where(i => Ts.IsWritten(i) && !node.Descendants().Contains(i)).Select(i => i.Text).ToHashSet(StringComparer.Ordinal);
        var declaredInside = Ts.Own(loop).Where(d => d.Kind == "variable_declarator" && d.Parent?.Kind == "lexical_declaration").Select(d => d.Field("name")?.Text)
            .Append(loop.Kind == "for_in_statement" && loop.Field("kind")?.Text is "let" or "const" ? loop.Field("left")?.Text : null).ToHashSet();
        var captured = node.Field("body")!.Descendants().Append(node.Field("body")!).FirstOrDefault(i => i.Kind == "identifier" && changed.Contains(i.Text) && !declaredInside.Contains(i.Text) && !Ts.Parameters(node).Exists(p => Ts.ParameterName(p) == i.Text));
        return captured is not null ? At(node, $"Every function made here sees the last value of {captured.Text}. Copy it to a const inside the loop.") : null;
    }
}
