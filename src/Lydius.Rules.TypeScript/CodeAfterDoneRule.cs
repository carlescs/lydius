using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Statements after <c>done()</c> in a test: the test is over, and their failures are lost or blamed on another.
/// </summary>
[LydiusRule(
    "typescript/code-after-done",
    FindingKind.Sast,
    "Statement after done()",
    Severity.Medium,
    "Statements after done() in a test: the test is over, and their failures are lost or blamed on another.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6079",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class CodeAfterDoneRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call && Ts.Callee(call) == "done" && Ts.Args(call).Count == 0 && Ts.Sibling(node, 1) is { Kind: "expression_statement" } next && Ts.IsInTest(node) && node.Ancestors().Where(Calls.IsFunction).Any(f => Ts.Parameters(f).Exists(p => Ts.ParameterName(p) == "done")) ? At(next, "The test is already over when this runs. Call done() last.") : null;
}
