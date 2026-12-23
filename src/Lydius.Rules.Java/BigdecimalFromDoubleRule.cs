using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new BigDecimal(0.1)</c> is 0.1000000000000000055….
/// </summary>
[LydiusRule(
    "java/bigdecimal-from-double",
    FindingKind.Sast,
    "BigDecimal created from a fraction",
    Severity.Medium,
    "new BigDecimal(0.1) is 0.1000000000000000055….",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2111",
    Group = "Reliability")]
public sealed class BigdecimalFromDoubleRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.math.BigDecimal") && J.Args(node) is [{ } value, ..] && J.Primitive(value) is "double" or "float" ? At(node, "The double is not exact, and all its digits end up in the result. Use BigDecimal.valueOf, or a text.") : null;
}
