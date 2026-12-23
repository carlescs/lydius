using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables and functions declared inside a function that nothing reads (names that start with <c>_</c> and
/// destructured ones are left out).
/// </summary>
[LydiusRule(
    "typescript/unused-local",
    FindingKind.Sast,
    "Local variable never used",
    Severity.Low,
    "Variables and functions declared inside a function that nothing reads (names that start with _ and destructured ones are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1481",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedLocalRule() : TypeScriptNodeRule("variable_declarator", "function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name") is { Kind: "identifier" } name && name.Text[0] != '_' && Calls.EnclosingFunction(node) is { } function && node.Parent?.Parent?.Kind != "for_in_statement" && Ts.Count(node.Tree, name.Text) == 1 && !function.Descendants("call_expression").Any(c => Ts.Callee(c) == "eval")
            && !node.Tree.Nodes("nested_identifier", "jsx_namespace_name").Any(n => n.Text.StartsWith(name.Text, StringComparison.Ordinal)) && !node.Tree.Root.Children.Any(c => c.IsError)
            ? At(name, $"Nothing uses {name.Text}. Remove it.")
            : null;
}
