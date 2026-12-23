using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(…)</c> directly in a <c>describe</c>: it runs while tests are collected, before any hook.
/// </summary>
[LydiusRule(
    "typescript/assertion-outside-test",
    FindingKind.Sast,
    "Assertion outside of a test",
    Severity.Medium,
    "expect(…) directly in a describe: it runs while tests are collected, before any hook.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8784",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AssertionOutsideTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "expect" && Calls.EnclosingFunction(node) is { Parent: { Kind: "arguments", Parent: { } suite } } && Ts.IsSuite(suite) ? At(node, "This runs before the tests and their hooks. Put it in it().") : null;
}
