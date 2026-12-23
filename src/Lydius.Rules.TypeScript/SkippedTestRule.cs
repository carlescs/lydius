using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>it.skip</c>, <c>xit</c>, <c>describe.skip</c> and <c>xdescribe</c> without a comment that says why.
/// </summary>
[LydiusRule(
    "typescript/skipped-test",
    FindingKind.Sast,
    "Skipped test",
    Severity.Low,
    "it.skip, xit, describe.skip and xdescribe without a comment that says why.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1607",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SkippedTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { } callee && (Ts.IsTest(node) || Ts.IsSuite(node)) && (callee.Text is "xit" or "xtest" or "xdescribe" || callee.Kind == "member_expression" && callee.Field("property")?.Text == "skip") && !node.Tree.Nodes("comment").Any(c => c.EndLine == node.StartLine - 1 || c.StartLine == node.StartLine)
            ? At(callee, "Fix or remove this test, or say in a comment why it is skipped.")
            : null;
}
