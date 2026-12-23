using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(f()).toThrow()</c> runs <c>f</c> before <c>expect</c> can catch the error; and <c>expect(async () =&gt;
/// …).toThrow()</c> never sees it.
/// </summary>
[LydiusRule(
    "typescript/throwing-assertion-without-function",
    FindingKind.Sast,
    "toThrow on the result instead of the function",
    Severity.High,
    "expect(f()).toThrow() runs f before expect can catch the error; and expect(async () => …).toThrow() never sees it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9072",
    Group = "Tests")]
public sealed class ThrowingAssertionWithoutFunctionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is "toThrow" or "toThrowError" && Ts.Expectation(node) is { } expectation && Ts.Args(expectation) is [{ } value] && !node.Descendants("property_identifier").Any(p => p.Text is "rejects" or "resolves") && (value.Kind == "arrow_function" && Ts.IsAsync(value) || value.Kind == "call_expression" && Calls.CalleeName(value) is not ("bind" or "partial") && !value.Descendants("arrow_function").Any() && node.Tree.Nodes("function_declaration").Any(f => f.Field("name")?.Text == Ts.Callee(value) && f.Field("body") is { } body && !body.Descendants("return_statement").Any())))
        {
            return At(value, value.Kind == "arrow_function" ? "An async function never throws. Use await expect(…).rejects.toThrow()." : "This throws before expect can catch it. Pass a function: () => ….");
        }

        return null;
    }
}
