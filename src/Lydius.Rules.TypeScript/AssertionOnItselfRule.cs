using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(a).toBe(a)</c> and <c>assert.equal(a, a)</c>: they always pass.
/// </summary>
[LydiusRule(
    "typescript/assertion-on-itself",
    FindingKind.Sast,
    "Assertion that compares a value with itself",
    Severity.Medium,
    "expect(a).toBe(a) and assert.equal(a, a): they always pass.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5863",
    Group = "Tests")]
public sealed class AssertionOnItselfRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "toBe" or "toEqual" or "toStrictEqual" or "toBeCloseTo" or "equal" or "strictEqual" or "deepEqual" or "deepStrictEqual" or "eql" && Ts.Args(node) is [var first, ..] and var args
            && (Ts.Expectation(node) is { } expectation ? Ts.Args(expectation).FirstOrDefault() : Calls.Receiver(node)?.Text is "assert" ? args.ElementAtOrDefault(1) : null) is { } other && Ts.Same(first, other) && Ts.IsPure(first) && !Ts.IsLiteral(first)
            ? At(node, "Both sides are the same, so this always passes. Compare with what is expected.")
            : null;
}
