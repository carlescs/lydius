using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>await waitFor(() =&gt; screen.getBy…())</c>, which is <c>await screen.findBy…()</c>.
/// </summary>
[LydiusRule(
    "typescript/get-by-in-wait-for",
    FindingKind.Sast,
    "waitFor with a query findBy would do",
    Severity.Info,
    "await waitFor(() => screen.getBy…()), which is await screen.findBy…().",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9020",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class GetByInWaitForRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Callee(node) == "waitFor" && Ts.Args(node) is [{ } callback, ..] && Calls.IsFunction(callback) && (callback.Field("body") is { Kind: "statement_block" } block ? Ts.Only(block)?.NamedChildren.FirstOrDefault() : callback.Field("body")) is { Kind: "call_expression" } call
            && (Calls.CalleeName(call) == "toBeInTheDocument" && Ts.Expectation(call) is { } expectation && call.Field("function")?.Field("object")?.Equals(expectation) == true ? Ts.Args(expectation).FirstOrDefault() : call) is { Kind: "call_expression" } query && Calls.CalleeName(query)?.StartsWith("getBy", StringComparison.Ordinal) == true)
        {
            return At(node, "findBy… waits for the element itself.");
        }

        return null;
    }
}
