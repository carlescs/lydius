using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>var</c> declarations and functions with the name of an earlier one in the same function.
/// </summary>
[LydiusRule(
    "typescript/variable-redeclared",
    FindingKind.Sast,
    "Variable declared twice",
    Severity.Medium,
    "var declarations and functions with the name of an earlier one in the same function.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2814",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class VariableRedeclaredRule() : TypeScriptNodeRule("variable_declarator", "function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is not { Kind: "identifier" } name || node.Kind == "variable_declarator" && node.Parent?.Kind != "variable_declaration" || node.Kind == "function_declaration" && node.Parent?.Kind is "export_statement")
        {
            return null;
        }

        var scope = Calls.EnclosingFunction(node) ?? node.Tree.Root;
        var earlier = Ts.Own(scope).TakeWhile(d => !d.Equals(node)).Any(d => d.Kind is "variable_declarator" or "function_declaration" && d.Field("name")?.Text == name.Text && (d.Parent?.Kind != "lexical_declaration") && !IsOtherBranch(d, node));
        return earlier ? At(name, $"{name.Text} is declared earlier in this function. Use another name, or assign to it.") : null;
    }

    private static bool IsOtherBranch(TsNode first, TsNode second) => first.Kind == "function_declaration" && !first.Parent!.Equals(second.Parent) || first.Parent?.Parent?.Kind is "for_statement" or "for_in_statement" || second.Parent?.Parent?.Kind is "for_statement" or "for_in_statement";
}
