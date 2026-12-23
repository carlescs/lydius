using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Error('…');</c> as a statement: <c>throw</c> was forgotten.
/// </summary>
[LydiusRule(
    "typescript/error-not-thrown",
    FindingKind.Sast,
    "Error created but not thrown",
    Severity.High,
    "new Error('…'); as a statement: throw was forgotten.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3984",
    Group = "Reliability")]
public sealed class ErrorNotThrownRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "expression_statement" } && node.Field("constructor") is { Kind: "identifier" } type && type.Text.EndsWith("Error", StringComparison.Ordinal) ? At(node, "This error goes nowhere. Write throw before it.") : null;
}
