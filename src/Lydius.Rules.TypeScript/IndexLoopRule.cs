using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for (let i = 0; i &lt; list.length; i++)</c> where the body only reads <c>list[i]</c>.
/// </summary>
[LydiusRule(
    "typescript/index-loop",
    FindingKind.Sast,
    "Loop with an index used only to read the element",
    Severity.Info,
    "for (let i = 0; i < list.length; i++) where the body only reads list[i].",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4138",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IndexLoopRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("condition") is not { } condition || Ts.Inner(condition.Kind == "expression_statement" ? condition.NamedChildren.First() : condition) is not { Kind: "binary_expression" } check || Ts.Op(check) != "<" || check.Field("left") is not { Kind: "identifier" } counter
            || check.Field("right") is not { Kind: "member_expression" } length || length.Field("property")?.Text != "length" || length.Field("object") is not { } list || node.Field("body") is not { } body || node.Field("increment") is not { Kind: "update_expression" }
            || node.Field("initializer")?.NamedChildren.Count(c => c.Kind == "variable_declarator") is not 1 || node.Field("initializer")!.Descendants("number").FirstOrDefault()?.Text != "0")
        {
            return null;
        }

        var uses = body.Descendants("identifier").Where(i => i.Text == counter.Text).ToList();
        return uses.Count > 0 && uses.TrueForAll(u => u.Parent is { Kind: "subscript_expression" } element && Ts.Same(element.Field("object"), list) && !Ts.IsWritten(element) && !(element.Parent is { Kind: "unary_expression" } unary && Ts.Op(unary) == "delete")) && Ts.IsPure(list)
            ? At(node, "Write for (const item of …), which says the same without an index.")
            : null;
    }
}
