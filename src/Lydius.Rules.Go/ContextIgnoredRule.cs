using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// context.Background or context.TODO in a function that is given a context, so cancelling the call does not reach
/// what it starts.
/// </summary>
[LydiusRule(
    "go/context-ignored",
    FindingKind.Sast,
    "Context of the caller ignored",
    Severity.Low,
    "context.Background or context.TODO in a function that is given a context, so cancelling the call does not reach what it starts.",
    HelpUri = "https://pkg.go.dev/context",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ContextIgnoredRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (!G.Calls(node, "context.Background", "context.TODO") || G.Function(node) is not { } function || !HasContext(function))
        {
            return null;
        }

        // if ctx == nil { ctx = context.Background() }, and work that outlives the call on purpose.
        var isDefault = node.Ancestors().TakeWhile(a => !a.Equals(function)).Any(a => a.Kind == "if_statement" && a.Field("condition")?.Descendants("nil").Any() == true);
        return isDefault || function.Parent?.Parent?.Kind is "defer_statement" or "go_statement" ? null : At(node, "Cancelling the caller's context does not stop this. Pass the context that the function got, or context.WithoutCancel of it.");
    }

    private static bool HasContext(GoNode function) => G.Parameters(function).Any(p => p.Name.Text != "_" && p.Type is { } type && type.Tree.Resolve(type) == "context.Context");
}
