using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>it.only</c>, <c>test.only</c>, <c>describe.only</c>, <c>fit</c> and <c>fdescribe</c>: every other test in the
/// file is skipped.
/// </summary>
[LydiusRule(
    "typescript/exclusive-test",
    FindingKind.Sast,
    "Only one test runs",
    Severity.High,
    "it.only, test.only, describe.only, fit and fdescribe: every other test in the file is skipped.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6426",
    Group = "Tests")]
public sealed class ExclusiveTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { } callee && (Ts.IsTest(node) || Ts.IsSuite(node)) && (callee.Text is "fit" or "fdescribe" || callee.Kind == "member_expression" && callee.Field("property")?.Text == "only" || callee.Text.Contains(".only.", StringComparison.Ordinal)) ? At(callee, "The other tests of this file no longer run. Remove .only.") : null;
}
