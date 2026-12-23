using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a !== null &amp;&amp; a !== undefined ? a : b</c> and <c>a != null ? a : b</c>.
/// </summary>
[LydiusRule(
    "typescript/nullish-coalescing",
    FindingKind.Sast,
    "Check for null that ?? does",
    Severity.Info,
    "a !== null && a !== undefined ? a : b and a != null ? a : b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6606",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NullishCoalescingRule() : TypeScriptNodeRule("ternary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("condition") is { } condition && Ts.Inner(condition) is { Kind: "binary_expression" } check && Ts.Op(check) == "!=" && check.Field("right") is { } nothing && Ts.IsNullish(nothing) && Ts.Same(check.Field("left"), node.Field("consequence")) ? At(node, $"Write {check.Field("left")!.Text} ?? ….") : null;
}
