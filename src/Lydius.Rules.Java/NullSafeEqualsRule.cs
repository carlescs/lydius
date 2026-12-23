using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a == null ? b == null : a.equals(b)</c>.
/// </summary>
[LydiusRule(
    "java/null-safe-equals",
    FindingKind.Sast,
    "equals with a null check by hand",
    Severity.Info,
    "a == null ? b == null : a.equals(b).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9390",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NullSafeEqualsRule() : JavaNodeRule("ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Inner(node.Field("condition")!) is { Kind: "binary_expression" } check && J.Op(check) == "==" && J.IsNull(check.Field("right")) && J.Inner(node.Field("consequence")!) is { Kind: "binary_expression" } other && J.Op(other) == "==" && J.IsNull(other.Field("right")) && node.Field("alternative") is { } equals && J.Name(equals) == "equals" && J.Same(J.Receiver(equals), check.Field("left")) ? At(node, "Use Objects.equals(a, b).") : null;
}
