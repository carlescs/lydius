using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Arrow functions and <c>.bind()</c> in the props of components (HTML elements are left out).
/// </summary>
[LydiusRule(
    "typescript/function-in-jsx-prop",
    FindingKind.Sast,
    "New function on every render",
    Severity.Info,
    "Arrow functions and .bind() in the props of components (HTML elements are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6480",
    Group = "React",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FunctionInJsxPropRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } element && !Jsx.IsHtml(element) && Jsx.ValueNode(node) is { } value && (value.Kind is "arrow_function" or "function_expression" || value.Kind == "call_expression" && Calls.CalleeName(value) == "bind") ? At(value, "Each render passes a new function, so memo does not help. Use useCallback.") : null;
}
