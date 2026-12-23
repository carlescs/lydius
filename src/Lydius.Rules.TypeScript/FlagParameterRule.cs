using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions whose whole body is an <c>if</c>/<c>else</c> on a boolean parameter.
/// </summary>
[LydiusRule(
    "typescript/flag-parameter",
    FindingKind.Sast,
    "Parameter that picks between two functions",
    Severity.Info,
    "Functions whose whole body is an if/else on a boolean parameter.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2301",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FlagParameterRule() : TypeScriptNodeRule("statement_block")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } function && Calls.IsFunction(function) && Ts.Only(node) is { Kind: "if_statement" } only && only.Field("alternative") is not null && only.Field("condition") is { } condition && Ts.Inner(condition) is { Kind: "identifier" } name && Ts.Parameters(function).Find(p => Ts.ParameterName(p) == name.Text) is { } parameter && (parameter.Text.Contains("boolean", StringComparison.Ordinal) || parameter.Text.Contains("= true", StringComparison.Ordinal) || parameter.Text.Contains("= false", StringComparison.Ordinal)) ? At(parameter, $"{name.Text} picks between two functions. Write two.") : null;
}
