using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// /* */ with nothing in it.
/// </summary>
[LydiusRule(
    "go/empty-comment",
    FindingKind.Sast,
    "Empty comment",
    Severity.Info,
    "/* */ with nothing in it.",
    HelpUri = "https://go.dev/doc/effective_go#commentary",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyCommentRule() : GoNodeRule("comment")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Text.StartsWith("/*", StringComparison.Ordinal) && node.Text.Length >= 4 && node.Text[2..^2].All(char.IsWhiteSpace) ? At(node, "The comment says nothing. Write it, or remove it.") : null;
}
