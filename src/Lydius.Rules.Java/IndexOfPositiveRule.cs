using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.indexOf("a") &gt; 0</c> misses a match at the start.
/// </summary>
[LydiusRule(
    "java/index-of-positive",
    FindingKind.Sast,
    "indexOf compared with > 0",
    Severity.Medium,
    "text.indexOf(\"a\") > 0 misses a match at the start.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2692",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class IndexOfPositiveRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == ">" && J.Integer(node.Field("right")) == 0 && node.Field("left") is { } left && J.Name(left) == "indexOf" && J.Args(left).Count == 1 ? At(node, "This misses a match at the start. Use >= 0, or contains.") : null;
}
