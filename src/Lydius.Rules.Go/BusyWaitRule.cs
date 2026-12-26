using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Loops that only ask again until something changes, and keep a processor busy.
/// </summary>
[LydiusRule(
    "go/busy-wait",
    FindingKind.Sast,
    "Loop that waits by spinning",
    Severity.Medium,
    "Loops that only ask again until something changes, and keep a processor busy.",
    HelpUri = "https://pkg.go.dev/sync#Cond",
    Group = "Reliability")]
public sealed class BusyWaitRule() : GoNodeRule("for_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var body = node.Field("body")!;
        var clause = node.NamedChildren.FirstOrDefault(c => c.Kind is not "comment" && !c.Equals(body));
        if (clause?.Kind is "for_clause" or "range_clause")
        {
            return null;
        }

        var statements = G.Statements(body);
        if (statements.Count == 0)
        {
            return clause is null || IsFlag(clause) ? At(node, Message) : null;
        }

        if (statements is not [{ } only])
        {
            return null;
        }

        if (only.Kind == "select_statement")
        {
            return only.NamedChildren.FirstOrDefault(c => c.Kind == "default_case") is { } fallback && G.Statements(fallback).Count == 0 ? At(node, Message) : null;
        }

        return clause is not null && IsFlag(clause) && G.Calls(G.CallOf(only), "runtime.Gosched", "time.Sleep") ? At(node, Message) : null;
    }

    private const string Message = "This keeps a processor busy, or notices the change late. Wait on a channel, a sync.WaitGroup or a sync.Cond.";

    /// <summary>A condition that only looks: variables, and Load of an atomic. Other calls may do the work of the loop.</summary>
    private static bool IsFlag(GoNode condition) => condition.Descendants("call_expression").Append(condition).Where(n => n.Kind == "call_expression")
        .All(c => G.Name(c) is "Load" && G.Args(c).Count == 0 || G.Called(c)?.StartsWith("sync/atomic.Load", StringComparison.Ordinal) == true) && !condition.Descendants("unary_expression").Append(condition).Any(n => n.Kind == "unary_expression" && G.Op(n) == "<-");
}
