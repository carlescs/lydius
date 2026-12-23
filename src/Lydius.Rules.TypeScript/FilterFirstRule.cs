using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.filter(…)[0]</c>, <c>.at(0)</c>, <c>.shift()</c> and <c>.pop()</c> look at every element: <c>find</c> and
/// <c>findLast</c> stop at the first.
/// </summary>
[LydiusRule(
    "typescript/filter-first",
    FindingKind.Sast,
    "filter to find one",
    Severity.Info,
    "a.filter(…)[0], .at(0), .shift() and .pop() look at every element: find and findLast stop at the first.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7750",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class FilterFirstRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "filter" && Ts.Callback(node) is not null && node.Parent is { } parent && (parent.Kind == "subscript_expression" && parent.Field("object")?.Equals(node) == true && parent.Field("index")?.Text == "0" && !Ts.IsWritten(parent)
            || parent.Kind == "member_expression" && parent.Parent is { Kind: "call_expression" } outer && (parent.Field("property")?.Text is "shift" or "pop" && Ts.Args(outer).Count == 0 || parent.Field("property")?.Text == "at" && Ts.Args(outer) is [{ Text: "0" or "-1" }])) ? At(parent, "It looks at every element. Use find, or findLast for the last one.") : null;
}
