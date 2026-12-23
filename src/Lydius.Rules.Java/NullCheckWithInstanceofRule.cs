using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a != null &amp;&amp; a instanceof B</c>: <c>null</c> is no instance of anything.
/// </summary>
[LydiusRule(
    "java/null-check-with-instanceof",
    FindingKind.Sast,
    "null check next to instanceof",
    Severity.Info,
    "a != null && a instanceof B: null is no instance of anything.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4201",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NullCheckWithInstanceofRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == "&&" && J.Inner(node.Field("left")!) is { Kind: "binary_expression" } check && J.Op(check) == "!=" && J.IsNull(check.Field("right")) && J.Inner(node.Field("right")!) is { Kind: "instanceof_expression" } test && J.Same(check.Field("left"), test.Field("left")) ? At(check, "instanceof is false for null. Remove this.") : null;
}
