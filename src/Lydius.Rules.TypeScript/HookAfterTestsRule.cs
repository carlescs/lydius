using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>beforeEach</c> and <c>beforeAll</c> after a test of the same suite: they also run for the tests above.
/// </summary>
[LydiusRule(
    "typescript/hook-after-tests",
    FindingKind.Sast,
    "Hook between the tests",
    Severity.Info,
    "beforeEach and beforeAll after a test of the same suite: they also run for the tests above.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8782",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class HookAfterTestsRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsHook(node) && Ts.Callee(node) is "beforeEach" or "beforeAll" or "before" && node.Parent?.Parent is { } block && block.NamedChildren.TakeWhile(s => !s.Equals(node.Parent)).Any(s => s.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } other && (Ts.IsTest(other) || Ts.IsSuite(other)))
            ? At(node.Field("function")!, "This also runs for the tests above. Put it before them.")
            : null;
}
