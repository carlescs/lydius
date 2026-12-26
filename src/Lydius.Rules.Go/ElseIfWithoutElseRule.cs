using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Chains of else if that do not say what happens otherwise.
/// </summary>
[LydiusRule(
    "go/else-if-without-else",
    FindingKind.Sast,
    "else if without else",
    Severity.Info,
    "Chains of else if that do not say what happens otherwise.",
    HelpUri = "https://go.dev/doc/effective_go#if",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ElseIfWithoutElseRule() : GoNodeRule("if_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        G.IsElseIf(node) && node.Field("alternative") is null ? At(node, "Say what happens when no condition holds, also when it is nothing.") : null;
}
