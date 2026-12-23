using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Object.assign({}, a)</c>, which is <c>{ ...a }</c>.
/// </summary>
[LydiusRule(
    "typescript/object-spread",
    FindingKind.Sast,
    "Object.assign to a new object",
    Severity.Info,
    "Object.assign({}, a), which is { ...a }.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6661",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ObjectSpreadRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "Object.assign" && Ts.Args(node) is [{ Kind: "object" }, _, ..] and var args && !args.Exists(a => a.Kind == "spread_element") ? At(node, "Write { ...a }.") : null;
}
