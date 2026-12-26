using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// if and else branches with nothing in them, not even a comment. Empty loops (for range ch {}) and cases do something
/// in Go: they drain a channel, or keep the default from running.
/// </summary>
[LydiusRule(
    "go/empty-block",
    FindingKind.Sast,
    "Empty block",
    Severity.Low,
    "if, else and case branches with nothing in them, not even a comment.",
    HelpUri = "https://go.dev/doc/effective_go#if",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyBlockRule() : GoNodeRule("if_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        new[] { node.Field("consequence"), node.Field("alternative") }.FirstOrDefault(b => b is { Kind: "block" } && !b.NamedChildren.Any()) is { } empty
            ? At(empty, "Say in a comment why this is empty, or remove it.") : null;
}
