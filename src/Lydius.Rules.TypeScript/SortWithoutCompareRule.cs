using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>sort()</c> without a compare function on an array of numbers: 10 comes before 9.
/// </summary>
[LydiusRule(
    "typescript/sort-without-compare",
    FindingKind.Sast,
    "Numbers sorted as text",
    Severity.Medium,
    "sort() without a compare function on an array of numbers: 10 comes before 9.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2871",
    Group = "Reliability")]
public sealed class SortWithoutCompareRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "sort" or "toSorted" && Ts.Args(node).Count == 0 && Calls.Receiver(node) is { } list && IsNumbers(list) ? At(node, "Without a compare function these are sorted as text: 10 comes before 9. Pass (a, b) => a - b.") : null;

    private static bool IsNumbers(TsNode list) => list.Kind switch
    {
        "array" => list.NamedChildren.Any() && list.NamedChildren.All(e => e.Kind == "number"),
        "identifier" => Calls.EnclosingFunction(list) is var function && (function ?? list.Tree.Root) is { } scope
            && (scope.Descendants("variable_declarator").Any(d => d.Field("name")?.Text == list.Text && (d.Field("type")?.Text.TrimStart(':', ' ') is "number[]" or "Array<number>" || d.Field("type") is null && d.Field("value") is { Kind: "array" } value && IsNumbers(value)))
                || function is not null && Ts.Parameters(function).Exists(p => Ts.ParameterName(p) == list.Text && p.Field("type")?.Text.TrimStart(':', ' ') is "number[]" or "readonly number[]" or "Array<number>")),
        _ => false,
    };
}
