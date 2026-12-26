using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Semicolons with no statement before them.
/// </summary>
[LydiusRule(
    "go/empty-statement",
    FindingKind.Sast,
    "Empty statement",
    Severity.Low,
    "Semicolons with no statement before them.",
    HelpUri = "https://go.dev/doc/effective_go#semicolons",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyStatementRule() : GoNodeRule("empty_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Text == ";" ? At(node, "There is no statement here. Remove the semicolon.") : null;
}
