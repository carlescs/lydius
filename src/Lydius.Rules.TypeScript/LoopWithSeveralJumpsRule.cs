using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Loops with more than one <c>break</c> or <c>continue</c> of their own.
/// </summary>
[LydiusRule(
    "typescript/loop-with-several-jumps",
    FindingKind.Sast,
    "Loop with several break or continue statements",
    Severity.Info,
    "Loops with more than one break or continue of their own.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-135",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LoopWithSeveralJumpsRule() : TypeScriptNodeRule("for_statement", "for_in_statement", "while_statement", "do_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Descendants().Count(d => d.Kind is "break_statement" or "continue_statement" && d.Ancestors().First(a => a.Kind is "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "switch_statement").Equals(node)) > 1 ? At(node, "It is hard to see when this ends. Move a part to a function, or put the conditions together.") : null;
}
