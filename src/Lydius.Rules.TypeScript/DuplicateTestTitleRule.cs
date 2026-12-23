using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Tests with the same title in the same suite.
/// </summary>
[LydiusRule(
    "typescript/duplicate-test-title",
    FindingKind.Sast,
    "Two tests with the same title",
    Severity.Low,
    "Tests with the same title in the same suite.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8754",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class DuplicateTestTitleRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsTest(node) && Ts.Args(node)[0] is { Kind: "string" } title && node.Parent?.Parent is { } block && node.Field("function")?.Text.Contains("each", StringComparison.Ordinal) != true && block.NamedChildren.TakeWhile(s => !s.Equals(node.Parent)).Any(s => s.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } other && Ts.IsTest(other) && Ts.Same(Ts.Args(other)[0], title))
            ? At(title, "Another test of this suite has the same title, so a report cannot tell them apart.")
            : null;
}
