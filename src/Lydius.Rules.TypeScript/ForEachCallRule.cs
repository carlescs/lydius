using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>array.forEach(…)</c>: <c>for…of</c> also takes <c>break</c>, <c>return</c> and <c>await</c>.
/// </summary>
[LydiusRule(
    "typescript/for-each-call",
    FindingKind.Sast,
    "forEach instead of for…of",
    Severity.Info,
    "array.forEach(…): for…of also takes break, return and await.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7728",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ForEachCallRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "forEach" && Ts.Callback(node) is not null && node.Parent?.Kind == "expression_statement" ? At(node, "for…of also takes break, return and await.") : null;
}
