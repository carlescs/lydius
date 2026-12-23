using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Promise((resolve) =&gt; resolve(value))</c>, which <c>Promise.resolve(value)</c> does.
/// </summary>
[LydiusRule(
    "typescript/promise-constructor-wrapper",
    FindingKind.Sast,
    "new Promise that only resolves or rejects",
    Severity.Info,
    "new Promise((resolve) => resolve(value)), which Promise.resolve(value) does.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4634",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PromiseConstructorWrapperRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("constructor")?.Text == "Promise" && Ts.Args(node) is [{ } executor] && Calls.IsFunction(executor) && executor.Field("body") is { } body && Expression(body) is { Kind: "call_expression" } call
            && call.Field("function") is { Kind: "identifier" } called && Ts.Parameters(executor).FindIndex(p => Ts.ParameterName(p) == called.Text) is >= 0 and var index && Ts.Args(call).Count <= 1)
        {
            return At(node, $"Write Promise.{(index == 0 ? "resolve" : "reject")}(…).");
        }

        return null;
    }

    /// <summary>The only expression of a function body.</summary>
    private static TsNode? Expression(TsNode body)
    {
        if (body.Kind != "statement_block")
        {
            return body;
        }

        return Ts.Only(body) is { Kind: "expression_statement" } only ? only.NamedChildren.First() : null;
    }
}
