using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>vi.mock</c> and <c>jest.mock</c> in a test or hook: they are moved to the top of the file, whatever stands
/// around them.
/// </summary>
[LydiusRule(
    "typescript/mock-inside-function",
    FindingKind.Sast,
    "vi.mock inside a function",
    Severity.Medium,
    "vi.mock and jest.mock in a test or hook: they are moved to the top of the file, whatever stands around them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9169",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class MockInsideFunctionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "vi.mock" or "jest.mock" && Calls.EnclosingFunction(node) is not null && (Ts.Callee(node) == "vi.mock" || node.Tree.Nodes("import_statement").Any(i => Ts.Args(node).FirstOrDefault() is { } module && i.Field("source")?.Text == module.Text)) ? At(node, "This runs before everything else in the file, wherever it stands. Put it at the top, or use doMock.") : null;
}
