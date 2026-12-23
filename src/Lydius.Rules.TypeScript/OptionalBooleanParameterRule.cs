using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>flag?: boolean</c> has three values; with <c>flag = false</c> it has two.
/// </summary>
[LydiusRule(
    "typescript/optional-boolean-parameter",
    FindingKind.Sast,
    "Optional boolean without a default",
    Severity.Info,
    "flag?: boolean has three values; with flag = false it has two.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4798",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OptionalBooleanParameterRule() : TypeScriptNodeRule("optional_parameter")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("type")?.Text.TrimStart(':', ' ') == "boolean" && node.Parent?.Parent is { } function && function.Field("body") is not null && node.Field("value") is null ? At(node, "Three values are one too many for a yes or no. Give it a default.") : null;
}
