using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(value)</c> without a matcher, and matchers that are not called: <c>expect(value).toBeTruthy;</c>.
/// </summary>
[LydiusRule(
    "typescript/incomplete-assertion",
    FindingKind.Sast,
    "Assertion that checks nothing",
    Severity.Medium,
    "expect(value) without a matcher, and matchers that are not called: expect(value).toBeTruthy;.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2970",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class IncompleteAssertionRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.FirstOrDefault() is { } value && (value.Kind == "await_expression" ? value.NamedChildren.FirstOrDefault() : value) is { } expression && (expression.Kind == "call_expression" && Ts.Callee(expression) == "expect" && node.Tree.Nodes("call_expression").Any(Ts.IsTest)
            || expression.Kind == "member_expression" && Ts.Expectation(expression) is not null && expression.Field("property")?.Text is { } name && (name.StartsWith("to", StringComparison.Ordinal) && name is not "to" || name is "not" or "resolves" or "rejects")))
        {
            return At(expression, "This checks nothing. Add a matcher, and call it: .toBe(…).");
        }

        return null;
    }
}
