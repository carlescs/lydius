using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for</c> loops whose body also assigns the counter.
/// </summary>
[LydiusRule(
    "typescript/loop-counter-changed",
    FindingKind.Sast,
    "Loop counter changed in the body",
    Severity.Low,
    "for loops whose body also assigns the counter.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2310",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LoopCounterChangedRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("increment") is { Kind: "update_expression" or "augmented_assignment_expression" } step && (step.Field("argument") ?? step.Field("left")) is { Kind: "identifier" } counter && node.Field("body") is { } body
            && Ts.Own(body).FirstOrDefault(i => i.Kind == "identifier" && i.Text == counter.Text && Ts.IsWritten(i) && i.Parent?.Kind is "assignment_expression" or "augmented_assignment_expression" or "update_expression") is { } written
            ? At(written.Parent!, $"{counter.Text} also changes in the loop's step. Use while, or another variable.")
            : null;
}
