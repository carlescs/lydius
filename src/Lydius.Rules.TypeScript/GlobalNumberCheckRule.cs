using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>isNaN('a')</c> is true: the global functions turn their argument into a number. <c>Number.isNaN</c> does not.
/// </summary>
[LydiusRule(
    "typescript/global-number-check",
    FindingKind.Sast,
    "isNaN or isFinite that converts first",
    Severity.Info,
    "isNaN('a') is true: the global functions turn their argument into a number. Number.isNaN does not.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7773",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class GlobalNumberCheckRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "identifier", Text: "isNaN" or "isFinite" } name && Ts.Declared(node.Tree, name.Text).Count == 0 && !node.Tree.Nodes("import_specifier", "function_declaration").Any(d => d.Field("name")?.Text == name.Text) && Ts.Args(node) is [{ } value] && !(value.Kind == "call_expression" && Ts.Callee(value) is "Number" or "parseInt" or "parseFloat") ? At(node, $"It converts its argument first, so text is NaN too. Use Number.{name.Text}.") : null;
}
