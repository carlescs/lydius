using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>await screen.getBy…()</c>: it answers at once, or throws. <c>findBy…</c> waits.
/// </summary>
[LydiusRule(
    "typescript/awaited-synchronous-query",
    FindingKind.Sast,
    "await on a query that does not wait",
    Severity.Info,
    "await screen.getBy…(): it answers at once, or throws. findBy… waits.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9333",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AwaitedSynchronousQueryRule() : TypeScriptNodeRule("await_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call && Calls.CalleeName(call) is { } name && (name.StartsWith("getBy", StringComparison.Ordinal) || name.StartsWith("queryBy", StringComparison.Ordinal) || name.StartsWith("getAllBy", StringComparison.Ordinal) || name.StartsWith("queryAllBy", StringComparison.Ordinal)) && Ts.Root(call) == "screen" ? At(node, "This does not wait. Use findBy…, or remove await.") : null;
}
