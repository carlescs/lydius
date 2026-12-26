using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// The cancel function of context.WithCancel, WithTimeout and WithDeadline dropped, or called without defer, so a
/// return or panic before it leaks the context.
/// </summary>
[LydiusRule(
    "go/cancel-not-deferred",
    FindingKind.Sast,
    "Context that may never be cancelled",
    Severity.Medium,
    "The cancel function of context.WithCancel, WithTimeout and WithDeadline dropped, or called without defer, so a return or panic before it leaks the context.",
    HelpUri = "https://pkg.go.dev/context#WithCancel",
    Group = "Reliability")]
public sealed class CancelNotDeferredRule() : GoNodeRule("short_var_declaration", "assignment_statement", "var_spec")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var names = node.Kind == "var_spec" ? [.. node.Fields("name").Where(n => n.IsNamed)] : G.Items(node.Field("left"));
        var values = G.Items(node.Field(node.Kind == "var_spec" ? "value" : "right"));
        if (values is not [{ } call] || !G.Calls(call, "context.WithCancel", "context.WithTimeout", "context.WithDeadline", "context.WithCancelCause", "context.WithTimeoutCause", "context.WithDeadlineCause") || names is not [_, { Kind: "identifier" } cancel])
        {
            return null;
        }

        if (cancel.Text == "_")
        {
            return At(call, "Nothing can end this context, so it and its timer stay until the parent ends. Keep the cancel function and defer it.");
        }

        if (G.Function(node) is not { } function)
        {
            return null;
        }

        var uses = G.Uses(function, cancel).Where(u => u.StartIndex > node.EndIndex).ToList();
        var calls = uses.Where(u => u.Parent is { Kind: "call_expression" } use && u.Equals(use.Field("function"))).ToList();
        return calls.Count > 0 && calls.Count == uses.Count && calls.TrueForAll(c => c.Parent!.Parent?.Kind == "expression_statement" && function.Equals(G.Function(c))) && CanLeaveBefore(function, node, calls[0])
            ? At(call, $"A return or panic before {cancel.Text}() leaks the context. Write defer {cancel.Text}() on the next line.") : null;
    }

    /// <summary>Whether anything between the two can end the function: a return or a call. Loops cancel at the end of each round, where defer would wait.</summary>
    private static bool CanLeaveBefore(GoNode function, GoNode start, GoNode end) => !start.Ancestors().TakeWhile(a => !a.Equals(function)).Any(a => a.Kind == "for_statement")
        && G.Own(function).Any(n => n.Kind is "return_statement" or "call_expression" && n.StartIndex > start.EndIndex && n.EndIndex < end.StartIndex);
}
