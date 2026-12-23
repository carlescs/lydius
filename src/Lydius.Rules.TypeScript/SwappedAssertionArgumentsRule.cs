using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>assert.equal(1, f())</c> and <c>expect(1).toBe(f())</c>: the failure message says it the wrong way round.
/// </summary>
[LydiusRule(
    "typescript/swapped-assertion-arguments",
    FindingKind.Sast,
    "Expected and actual value swapped",
    Severity.Low,
    "assert.equal(1, f()) and expect(1).toBe(f()): the failure message says it the wrong way round.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3415",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SwappedAssertionArgumentsRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.Receiver(node) is { } target && (target.Text is "assert" && Calls.CalleeName(node) is "equal" or "strictEqual" or "deepEqual" or "deepStrictEqual" && Ts.Args(node) is [var first, var second, ..] && Ts.IsLiteral(first) && !Ts.IsLiteral(second)
            || target.Kind == "call_expression" && Ts.Callee(target) == "expect" && Calls.CalleeName(node) is "toBe" or "toEqual" or "toStrictEqual" && Ts.Args(target) is [{ Kind: "string" or "number" or "true" or "false" }] && Ts.Args(node) is [{ } value] && !Ts.IsLiteral(value) && value.Kind is not ("identifier"))
            ? At(node, "The message of a failure will say it the wrong way round. Put the actual value first.")
            : null;
}
