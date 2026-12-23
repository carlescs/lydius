using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>type Name = string;</c> for a built-in type.
/// </summary>
[LydiusRule(
    "typescript/redundant-type-alias",
    FindingKind.Sast,
    "Type alias that only renames",
    Severity.Info,
    "type Name = string; for a built-in type.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6564",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantTypeAliasRule() : TypeScriptNodeRule("type_alias_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("type_parameters") is null && node.Field("value") is { Kind: "predefined_type" } value && node.Parent?.Kind != "export_statement" ? At(node, $"Nothing tells this from {value.Text}, not even the compiler. Use {value.Text}.") : null;
}
