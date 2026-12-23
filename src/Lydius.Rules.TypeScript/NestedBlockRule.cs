using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Braces inside a block that belong to no statement and declare nothing.
/// </summary>
[LydiusRule(
    "typescript/nested-block",
    FindingKind.Sast,
    "Block without a purpose",
    Severity.Low,
    "Braces inside a block that belong to no statement and declare nothing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1199",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedBlockRule() : TypeScriptNodeRule("statement_block")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "statement_block" or "program" } && node.NamedChildren.Any() && !Ts.Statements(node).Exists(s => s.Kind is "lexical_declaration" or "function_declaration" or "class_declaration") && !node.Tree.Root.Children.Any(c => c.IsError) ? At(node, "Nothing belongs to these braces. Remove them, or make this a function.") : null;
}
