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
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is "toBe" or "toEqual" or "toStrictEqual" or "toBeCloseTo" or "equal" or "strictEqual" or "deepEqual" or "deepStrictEqual" or "eql" && Ts.Args(node) is [var first, ..]
            && Compared(node) is { } other && Ts.Same(first, other) && Ts.IsPure(first) && !Ts.IsLiteral(first))
        {
            return At(node, "Both sides are the same, so this always passes. Compare with what is expected.");
        }

        return null;
    }

    /// <summary>What <c>expect(…)</c> takes, or the second argument of an <c>assert</c> method.</summary>
    private static TsNode? Compared(TsNode node)
    {
        if (Ts.Expectation(node) is { } expectation)
        {
            return Ts.Args(expectation).FirstOrDefault();
        }

        return Calls.Receiver(node)?.Text is "assert" ? Ts.Args(node).ElementAtOrDefault(1) : null;
    }
}
