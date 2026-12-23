using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[...set].length</c> and <c>Array.from(new Set(a)).length</c>, where <c>size</c> says it.
/// </summary>
[LydiusRule(
    "typescript/set-copied-for-size",
    FindingKind.Sast,
    "Set copied to count it",
    Severity.Info,
    "[...set].length and Array.from(new Set(a)).length, where size says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7777",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SetCopiedForSizeRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("property")?.Text == "length" && node.Field("object") is { } value && (value.Kind == "array" && value.NamedChildren.ToList() is [{ Kind: "spread_element" } spread] ? spread.NamedChildren.FirstOrDefault() : value.Kind == "call_expression" && Ts.Callee(value) == "Array.from" && Ts.Args(value) is [var only] ? only : null) is { } source && (IsSet(source) || source.Kind == "identifier" && Ts.Declared(node.Tree, source.Text) is [{ } declared] && (declared.Kind == "variable_declarator" ? declared : declared.Parent)?.Field("value") is { } made && IsSet(made)) ? At(node, "Use size.") : null;

    private static bool IsSet(TsNode node) => node.Kind == "new_expression" && Ts.Callee(node) is "Set" or "Map";
}
