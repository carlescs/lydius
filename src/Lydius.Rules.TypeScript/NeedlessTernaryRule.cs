using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a ? true : false</c> and <c>a ? a : b</c>.
/// </summary>
[LydiusRule(
    "typescript/needless-ternary",
    FindingKind.Sast,
    "Conditional expression that is not needed",
    Severity.Info,
    "a ? true : false and a ? a : b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6644",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NeedlessTernaryRule() : TypeScriptNodeRule("ternary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("consequence") is { } yes && node.Field("alternative") is { } no && (yes.Kind is "true" or "false" && no.Kind is "true" or "false" && yes.Kind != no.Kind || yes.Kind == "identifier" && Ts.Same(node.Field("condition"), yes)))
        {
            return At(node, yes.Kind == "identifier" ? $"Write {yes.Text} || …." : "Use the condition itself, or !! for a boolean.");
        }

        return null;
    }
}
