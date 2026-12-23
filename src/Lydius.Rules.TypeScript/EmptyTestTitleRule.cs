using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Tests and suites whose title is empty.
/// </summary>
[LydiusRule(
    "typescript/empty-test-title",
    FindingKind.Sast,
    "Test without a title",
    Severity.Low,
    "Tests and suites whose title is empty.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8781",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class EmptyTestTitleRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.IsTest(node) || Ts.IsSuite(node))
        {
            return Ts.Args(node)[0] is { Kind: "string" or "template_string" } title && TsSyntaxTree.StringValue(title) is { } text && string.IsNullOrWhiteSpace(text) ? At(title, "Say what this checks.") : null;
        }

        return null;
    }
}
