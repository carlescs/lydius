using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Statements after return, break, continue, goto, panic or os.Exit in the same block.
/// </summary>
[LydiusRule(
    "go/unreachable-code",
    FindingKind.Sast,
    "Code that never runs",
    Severity.Medium,
    "Statements after return, break, continue, goto, panic or os.Exit in the same block.",
    HelpUri = "https://cwe.mitre.org/data/definitions/561.html",
    Group = "Reliability")]
public sealed class UnreachableCodeRule() : GoNodeRule("statement_list")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        var statements = node.NamedChildren.Where(c => c.Kind is not ("comment" or "empty_statement")).ToList();
        var end = statements.FindIndex(Ends);
        return end >= 0 && end + 1 < statements.Count && statements[end + 1] is { } next && !statements.Skip(end + 1).Any(s => s.Kind == "labeled_statement") && !(next.Kind == "return_statement" && G.CallOf(statements[end]) is not null)
            ? At(next, "Nothing gets here. Remove it, or the statement that ends the block.") : null;
    }

    /// <summary>A return after panic or os.Exit is left out: compilers and linters ask for it.</summary>
    private static bool Ends(GoNode statement) => statement.Kind is "return_statement" or "break_statement" or "continue_statement" or "goto_statement"
        || G.CallOf(statement) is { } call && (call.Field("function")?.Text == "panic" || G.Calls(call, "os.Exit", "log.Fatal", "log.Fatalf", "log.Fatalln"));
}
