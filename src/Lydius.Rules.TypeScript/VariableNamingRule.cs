using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables and parameters with an underscore in the middle (constants in UPPER_CASE are left out).
/// </summary>
[LydiusRule(
    "typescript/variable-naming",
    FindingKind.Sast,
    "Variable not in camelCase",
    Severity.Low,
    "Variables and parameters with an underscore in the middle (constants in UPPER_CASE are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-117",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VariableNamingRule() : TypeScriptNodeRule("variable_declarator", "required_parameter")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("name") ?? node.Field("pattern")) is { Kind: "identifier" } name && name.Text.Trim('_', '$') is { } text && text.Contains('_', StringComparison.Ordinal) && text.Any(char.IsAsciiLetterLower) ? At(name, $"Write {name.Text} in camelCase, as the rest of the code.") : null;
}
