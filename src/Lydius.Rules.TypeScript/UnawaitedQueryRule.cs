using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>findBy…</c>, <c>waitFor</c> and <c>userEvent</c> calls as statements, without <c>await</c>.
/// </summary>
[LydiusRule(
    "typescript/unawaited-query",
    FindingKind.Sast,
    "Testing Library promise that nobody awaits",
    Severity.High,
    "findBy…, waitFor and userEvent calls as statements, without await.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9026",
    Group = "Tests")]
public sealed class UnawaitedQueryRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "expression_statement" && Calls.CalleeName(node) is { } name && (name.StartsWith("findBy", StringComparison.Ordinal) || name.StartsWith("findAllBy", StringComparison.Ordinal) || Ts.Callee(node) is "waitFor" or "waitForElementToBeRemoved" || Ts.Root(node) == "userEvent" && name is "click" or "dblClick" or "type" or "clear" or "hover" or "tab" or "keyboard" or "selectOptions" or "upload" or "paste")
            && node.Tree.Imports.Values.Any(i => i.Module.StartsWith("@testing-library/", StringComparison.Ordinal)) ? At(node, "The test goes on before this is done. Await it.") : null;
}
