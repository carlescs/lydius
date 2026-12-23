using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a! == b</c> looks like <c>a !== b</c>, and <c>a?.b!</c> hides that it may be missing.
/// </summary>
[LydiusRule(
    "typescript/misleading-non-null",
    FindingKind.Sast,
    "Non-null assertion that reads as an operator",
    Severity.Medium,
    "a! == b looks like a !== b, and a?.b! hides that it may be missing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6568",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisleadingNonNullRule() : TypeScriptNodeRule("non_null_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "binary_expression" } parent && Ts.Op(parent) is "==" or "===" && node.Equals(parent.Field("left")) && node.Tree.Text.ElementAtOrDefault(node.EndIndex) is ' ' or '=' || node.NamedChildren.FirstOrDefault() is { Kind: "member_expression" or "call_expression" } chain && chain.Children.Any(c => c.Kind is "?." or "optional_chain")
            ? At(node, "This reads like another operator, or takes back what ?. says. Remove the !.")
            : null;
}
