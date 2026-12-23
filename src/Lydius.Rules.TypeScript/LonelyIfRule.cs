using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>else { if (…) { … } }</c>, which is <c>else if</c>.
/// </summary>
[LydiusRule(
    "typescript/lonely-if",
    FindingKind.Sast,
    "if alone in an else block",
    Severity.Info,
    "else { if (…) { … } }, which is else if.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6660",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class LonelyIfRule() : TypeScriptNodeRule("else_clause")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is { Kind: "statement_block" } block && Ts.Only(block)?.Kind == "if_statement" && !block.NamedChildren.Any(c => c.Kind == "comment") ? At(node, "Write else if.") : null;
}
