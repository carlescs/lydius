using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.slice(a.length - 2)</c>, where <c>a.slice(-2)</c> says it.
/// </summary>
[LydiusRule(
    "typescript/length-minus-index",
    FindingKind.Sast,
    "Length taken off by hand",
    Severity.Info,
    "a.slice(a.length - 2), where a.slice(-2) says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7771",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class LengthMinusIndexRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "slice" or "splice" or "at" or "with" or "toSpliced" or "subarray" && Calls.Receiver(node) is { } array && Ts.Args(node).Find(a => a.Kind == "binary_expression" && Ts.Op(a) == "-" && a.Field("right")?.Kind == "number" && a.Field("left") is { Kind: "member_expression" } length && length.Field("property")?.Text == "length" && Ts.Same(length.Field("object"), array)) is { } index ? At(index, $"Write -{index.Field("right")!.Text}.") : null;
}
