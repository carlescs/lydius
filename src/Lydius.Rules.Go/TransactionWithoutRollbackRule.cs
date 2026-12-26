using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Database transactions that the function commits and never rolls back, so an early return keeps the connection.
/// </summary>
[LydiusRule(
    "go/transaction-without-rollback",
    FindingKind.Sast,
    "Transaction without rollback",
    Severity.Medium,
    "Database transactions that the function commits and never rolls back, so an early return keeps the connection.",
    HelpUri = "https://go.dev/doc/database/execute-transactions",
    Group = "Reliability")]
public sealed class TransactionWithoutRollbackRule() : GoNodeRule("short_var_declaration", "assignment_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Items(node.Field("right")) is not [{ Kind: "call_expression" } call] || G.Name(call) is not ("Begin" or "BeginTx" or "Beginx" or "BeginTxx" or "MustBegin") || G.Receiver(call) is null
            || G.Items(node.Field("left")) is not [{ Kind: "identifier" } transaction, ..] || transaction.Text == "_" || G.Function(node) is not { } function)
        {
            return null;
        }

        var uses = G.Uses(function, transaction).ToList();
        var isCommitted = uses.Exists(u => u.Parent is { Kind: "selector_expression" } member && member.Field("field")?.Text == "Commit");
        var isHandled = uses.Exists(u => u.Parent is { Kind: "selector_expression" } member && member.Field("field")?.Text is "Rollback" or "RollbackUnlessCommitted") || uses.Exists(u => u.StartIndex > node.EndIndex && IsGivenAway(u));
        return isCommitted && !isHandled ? At(call, $"When something fails before the commit, {transaction.Text} stays open and keeps its connection. Add defer {transaction.Text}.Rollback() after the error check.") : null;
    }

    /// <summary>Returned or stored, or deferred to a function that ends it; as an argument of a query helper it is still this function's.</summary>
    private static bool IsGivenAway(GoNode use) => G.Escapes(use) && (use.Parent is not { Kind: "argument_list" } arguments || arguments.Parent?.Parent?.Kind == "defer_statement");
}
