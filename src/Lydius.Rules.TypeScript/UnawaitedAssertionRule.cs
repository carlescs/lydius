using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(promise).resolves…</c> and <c>.rejects…</c> without <c>await</c> or <c>return</c>: the test ends before
/// they run.
/// </summary>
[LydiusRule(
    "typescript/unawaited-assertion",
    FindingKind.Sast,
    "Assertion on a promise that nobody awaits",
    Severity.High,
    "expect(promise).resolves… and .rejects… without await or return: the test ends before they run.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8780",
    Group = "Tests")]
public sealed class UnawaitedAssertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "expression_statement" && Ts.Root(node) == "expect" && node.Descendants("property_identifier").Any(p => p.Text is "resolves" or "rejects" && p.Parent is { Kind: "member_expression" } member && member.Field("object") is { Kind: "call_expression" } expectation && Ts.Callee(expectation) == "expect") ? At(node, "The test ends before this is checked. Await it.") : null;
}
