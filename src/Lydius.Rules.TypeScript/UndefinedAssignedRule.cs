using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a = undefined</c>: <c>null</c> says that a value was left out on purpose.
/// </summary>
[LydiusRule(
    "typescript/undefined-assigned",
    FindingKind.Sast,
    "Variable set to undefined",
    Severity.Info,
    "a = undefined: null says that a value was left out on purpose.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2138",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UndefinedAssignedRule() : TypeScriptNodeRule("assignment_expression", "variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("right") ?? node.Field("value")) is { Text: "undefined" } value ? At(value, "Use null for a value that is left out on purpose, or do not assign it.") : null;
}
