using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Statements that follow another on the same line.
/// </summary>
[LydiusRule(
    "go/several-statements-per-line",
    FindingKind.Sast,
    "Several statements on one line",
    Severity.Info,
    "Statements that follow another on the same line.",
    HelpUri = "https://go.dev/doc/effective_go#formatting",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeveralStatementsPerLineRule() : GoNodeRule("statement_list")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        var statements = node.NamedChildren.Where(c => c.Kind is not ("comment" or "empty_statement")).ToList();
        return statements.Where((s, i) => i > 0 && statements[i - 1].EndLine == s.StartLine).FirstOrDefault() is { } second && !(node.Parent?.Parent?.Kind == "func_literal" && node.StartLine == node.EndLine)
            ? At(second, "Put each statement on its own line.") : null;
    }
}
