using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(true).toBe(true)</c> and other assertions whose result never changes.
/// </summary>
[LydiusRule(
    "typescript/constant-assertion",
    FindingKind.Sast,
    "Assertion on a constant",
    Severity.Low,
    "expect(true).toBe(true) and other assertions whose result never changes.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5914",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ConstantAssertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Expectation(node) is { } expectation && !expectation.Equals(node) && node.Parent?.Kind == "expression_statement" && Ts.Args(expectation) is [{ } value] && (value.Kind is "true" or "false" or "number" or "string" or "null" or "undefined" or "array" or "object" && !value.NamedChildren.Any(c => c.Kind is not ("string_fragment" or "escape_sequence")))
            && (Ts.Args(node).Count == 0 || Ts.IsLiteral(Ts.Args(node)[0])) && Calls.CalleeName(node)?.StartsWith("toMatch", StringComparison.Ordinal) != true ? At(node, "This never tells anything about the code. Check a result, or use fail().") : null;
}
