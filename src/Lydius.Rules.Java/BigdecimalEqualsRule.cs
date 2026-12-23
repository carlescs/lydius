using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new BigDecimal("1.0").equals(new BigDecimal("1.00"))</c> is false: the number of decimals counts.
/// </summary>
[LydiusRule(
    "java/bigdecimal-equals",
    FindingKind.Sast,
    "BigDecimal compared with equals",
    Severity.Medium,
    "new BigDecimal(\"1.0\").equals(new BigDecimal(\"1.00\")) is false: the number of decimals counts.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9351",
    Group = "Reliability")]
public sealed class BigdecimalEqualsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && J.Args(node) is [{ } other] && J.Is(J.Receiver(node), "java.math.BigDecimal") && !(J.Method(node) is { } method && method.Field("name")?.Text == "equals") && !J.IsNull(other) ? At(node, "1.0 and 1.00 are not equal this way. Use compareTo(…) == 0.") : null;
}
