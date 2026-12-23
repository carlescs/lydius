using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>return;</c> as the last statement of a function and <c>continue;</c> as the last of a loop.
/// </summary>
[LydiusRule(
    "typescript/redundant-jump",
    FindingKind.Sast,
    "Jump at the end that does nothing",
    Severity.Info,
    "return; as the last statement of a function and continue; as the last of a loop.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3626",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantJumpRule() : TypeScriptNodeRule("return_statement", "continue_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (!node.NamedChildren.Any() && node.Parent is { Kind: "statement_block", Parent: { } owner } block && Ts.Statements(block)[^1].Equals(node) && (node.Kind == "return_statement" ? Calls.IsFunction(owner) : owner.Kind is "for_statement" or "for_in_statement" or "while_statement" or "do_statement") && Ts.Statements(block).Count > 1)
        {
            return At(node, "The end of the block does the same. Remove it.");
        }

        return null;
    }
}
