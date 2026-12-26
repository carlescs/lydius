using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Semicolons at the end of a line, which Go adds itself.
/// </summary>
[LydiusRule(
    "go/unnecessary-semicolon",
    FindingKind.Sast,
    "Semicolon at the end of a line",
    Severity.Info,
    "Semicolons at the end of a line, which Go adds itself.",
    HelpUri = "https://go.dev/doc/effective_go#semicolons",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class UnnecessarySemicolonRule() : GoNodeRule("statement_list")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        var semicolon = node.Children.FirstOrDefault(c => c.Kind == ";" && c.Text == ";" && (c.EndIndex >= node.Tree.Text.Length || node.Tree.Text.AsSpan(c.EndIndex).TrimStart(" \t\r") is ['\n', ..] or ['/', '/', ..]));
        return semicolon is not null ? At(semicolon, "Go ends the statement here by itself. Remove the semicolon.") : null;
    }
}
