using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>==</c> on <c>LocalDate</c>, <c>Instant</c>, <c>Optional</c> and other value types asks whether it is the same
/// object, not the same value.
/// </summary>
[LydiusRule(
    "java/value-type-identity",
    FindingKind.Sast,
    "Dates compared with ==",
    Severity.Medium,
    "== on LocalDate, Instant, Optional and other value types asks whether it is the same object, not the same value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8696",
    Group = "Reliability")]
public sealed class ValueTypeIdentityRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && node.Field("left") is { } left && node.Field("right") is { } right && !J.IsNull(left) && !J.IsNull(right) && IsValue(left) && IsValue(right) ? At(node, "This asks whether it is the same object. Use equals.") : null;

    private static bool IsValue(JavaNode node) => J.Is(node, "java.time.LocalDate", "java.time.LocalDateTime", "java.time.LocalTime", "java.time.Instant", "java.time.ZonedDateTime", "java.time.OffsetDateTime", "java.time.Duration", "java.time.Period", "java.time.Year", "java.time.YearMonth", "java.util.Optional", "java.util.OptionalInt", "java.util.OptionalLong", "java.util.OptionalDouble");
}
