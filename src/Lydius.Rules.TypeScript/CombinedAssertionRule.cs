using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(a &amp;&amp; b).toBe(true)</c>: a failure does not say which one it was.
/// </summary>
[LydiusRule(
    "typescript/combined-assertion",
    FindingKind.Sast,
    "Several conditions in one assertion",
    Severity.Info,
    "expect(a && b).toBe(true): a failure does not say which one it was.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9073",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CombinedAssertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "expect" or "assert" or "assert.ok" && Ts.Args(node) is [{ Kind: "binary_expression" } value, ..] && Ts.Op(value) == "&&" ? At(value, "A failure does not say which of the two it was. Write two assertions.") : null;
}
