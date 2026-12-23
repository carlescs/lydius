using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>describe('…', async () =&gt; …)</c>: tests declared after the first <c>await</c> are never registered.
/// </summary>
[LydiusRule(
    "typescript/async-suite",
    FindingKind.Sast,
    "describe with an async function",
    Severity.High,
    "describe('…', async () => …): tests declared after the first await are never registered.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8785",
    Group = "Tests")]
public sealed class AsyncSuiteRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsSuite(node) && Ts.Callback(node) is { } body && Ts.IsAsync(body) && !(node.Tree.Imports.Values.Any(i => i.Module is "vitest")) ? At(body, "The runner does not wait for this. Do asynchronous work in beforeAll.") : null;
}
