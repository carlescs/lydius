using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>{ ...(a || {}) }</c>: spreading <c>null</c> or <c>undefined</c> already adds nothing.
/// </summary>
[LydiusRule(
    "typescript/empty-spread-fallback",
    FindingKind.Sast,
    "Empty object to spread nothing",
    Severity.Info,
    "{ ...(a || {}) }: spreading null or undefined already adds nothing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7744",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class EmptySpreadFallbackRule() : TypeScriptNodeRule("spread_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "object" && node.NamedChildren.FirstOrDefault() is { } value && Ts.Inner(value) is { Kind: "binary_expression" } choice && Ts.Op(choice) is "||" or "??" && choice.Field("right") is { Kind: "object" } empty && !empty.NamedChildren.Any() ? At(node, $"Write ...{choice.Field("left")?.Text}: spreading undefined adds nothing.") : null;
}
