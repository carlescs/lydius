using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.filter(…).length &gt; 0</c> and <c>a.find(…) !== undefined</c>, where <c>some</c> stops at the first and says
/// it.
/// </summary>
[LydiusRule(
    "typescript/search-for-existence",
    FindingKind.Sast,
    "filter or find to see whether there is one",
    Severity.Info,
    "a.filter(…).length > 0 and a.find(…) !== undefined, where some stops at the first and says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7754",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SearchForExistenceRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is { } op && node.Field("left") is { } left && node.Field("right") is { } right && (left.Kind == "member_expression" && left.Field("property")?.Text == "length" && left.Field("object") is { Kind: "call_expression" } filter && Calls.CalleeName(filter) == "filter" && Ts.Callback(filter) is not null && (right.Text == "0" && op is ">" or "===" or "!==" or "==" or "!=" || right.Text == "1" && op is ">=" or "<")
            || left.Kind == "call_expression" && Calls.CalleeName(left) is "find" or "findLast" && Ts.Callback(left) is not null && right.Text == "undefined" && op is "===" or "!==" or "==" or "!="
            || left.Kind == "call_expression" && Calls.CalleeName(left) is "findIndex" or "findLastIndex" && Ts.Callback(left) is not null && right.Text == "-1" && op is "===" or "!==" or "==" or "!=" or ">") ? At(node, "Use some, which stops at the first and gives true or false.") : null;
}
