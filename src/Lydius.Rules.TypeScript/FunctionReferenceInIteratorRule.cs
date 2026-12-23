using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>map(parseInt)</c> and other built-ins with optional parameters passed as they are: they also get the index.
/// </summary>
[LydiusRule(
    "typescript/function-reference-in-iterator",
    FindingKind.Sast,
    "parseInt passed to map",
    Severity.Low,
    "map(parseInt) and other built-ins with optional parameters passed as they are: they also get the index.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7727",
    Group = "Reliability")]
public sealed class FunctionReferenceInIteratorRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "map" or "flatMap" && Ts.Args(node) is [{ Text: "parseInt" or "Number.parseInt" } function, ..] ? At(function, "map also passes the index, which is taken for the radix. Write (text) => parseInt(text, 10).") : null;
}
