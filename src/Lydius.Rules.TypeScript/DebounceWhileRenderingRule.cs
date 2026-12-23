using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Lodash's <c>debounce</c> and <c>throttle</c> called directly in a component: each render starts a new wait.
/// </summary>
[LydiusRule(
    "typescript/debounce-while-rendering",
    FindingKind.Sast,
    "debounce made again on every render",
    Severity.Medium,
    "Lodash's debounce and throttle called directly in a component: each render starts a new wait.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9114",
    Group = "React")]
public sealed class DebounceWhileRenderingRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { } callee && node.Tree.Resolve(callee) is { } name && (name.Module is "lodash" or "lodash-es" or "underscore" && name.Name is "debounce" or "throttle" || name.Module is "lodash/debounce" or "lodash/throttle" or "lodash.debounce" or "lodash.throttle") && Calls.EnclosingFunction(node) is { } function && Calls.FunctionName(function) is { Length: > 0 } component && char.IsAsciiLetterUpper(component[0]) && Ts.Own(function).Any(n => n.Kind is "jsx_element" or "jsx_self_closing_element")
            && node.Parent?.Kind is "variable_declarator" or "jsx_expression"
            ? At(node, "Each render makes a new one, so nothing is held back. Keep it with useMemo.")
            : null;
}
