using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>waitFor(() =&gt; expect(getBy…).not.toBeInTheDocument())</c>: <c>getBy…</c> throws once the element is gone.
/// </summary>
[LydiusRule(
    "typescript/wait-for-removed-getter",
    FindingKind.Sast,
    "Wait for something to go with a query that throws",
    Severity.Medium,
    "waitFor(() => expect(getBy…).not.toBeInTheDocument()): getBy… throws once the element is gone.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9153",
    Group = "Tests")]
public sealed class WaitForRemovedGetterRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "toBeInTheDocument" or "toBeNull" && Ts.Expectation(node) is { } expectation && Ts.Args(expectation) is [{ Kind: "call_expression" } query] && Calls.CalleeName(query) is { } name && (name.StartsWith("getBy", StringComparison.Ordinal) || name.StartsWith("getAllBy", StringComparison.Ordinal))
            && (Calls.CalleeName(node) == "toBeNull") != (node.Field("function")?.Field("object") is { Kind: "member_expression" } not && not.Field("property")?.Text == "not") ? At(query, "This throws when the element is not there, so the check never passes. Use queryBy….") : null;
}
