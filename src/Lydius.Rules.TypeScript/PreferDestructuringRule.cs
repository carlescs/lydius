using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const name = user.name</c>, where <c>const { name } = user</c> says it once.
/// </summary>
[LydiusRule(
    "typescript/prefer-destructuring",
    FindingKind.Sast,
    "Property copied to a variable of the same name",
    Severity.Info,
    "const name = user.name, where const { name } = user says it once.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3514",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PreferDestructuringRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("type") is null && node.Field("name") is { Kind: "identifier" } name && node.Field("value") is { Kind: "member_expression" } value && value.Field("property")?.Text == name.Text && !value.Text.Contains("?.", StringComparison.Ordinal) ? At(node, $"Write const {{ {name.Text} }} = {value.Field("object")?.Text}.") : null;
}
