using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'a' as 'a'</c> and <c>let x: 'a' = 'a'</c>, which <c>as const</c> says.
/// </summary>
[LydiusRule(
    "typescript/as-const",
    FindingKind.Sast,
    "Literal type written twice",
    Severity.Info,
    "'a' as 'a' and let x: 'a' = 'a', which as const says.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6590",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class AsConstRule() : TypeScriptNodeRule("as_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.ToList() is [var value, { Kind: "literal_type" } type] && value.Text == type.Text && value.Kind is "string" or "number" ? At(node, "Write as const.") : null;
}
