using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>synchronized</c> on a <c>String</c>, <c>Integer</c>, <c>LocalDate</c>, <c>Optional</c>…: other code may hold
/// the same object.
/// </summary>
[LydiusRule(
    "java/lock-on-value",
    FindingKind.Sast,
    "Lock on a string or boxed value",
    Severity.High,
    "synchronized on a String, Integer, LocalDate, Optional…: other code may hold the same object.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1860",
    Group = "Reliability")]
public sealed class LockOnValueRule() : JavaNodeRule("synchronized_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "parenthesized_expression") is { } holder && J.Inner(holder) is { } locked && (locked.Kind == "string_literal" || J.IsBoxed(locked) || J.Is(locked, "java.lang.String", "java.util.Optional", "java.time.LocalDate", "java.time.LocalTime", "java.time.LocalDateTime", "java.time.Instant", "java.time.Duration", "java.time.ZonedDateTime") && !J.IsNew(J.VariableOf(locked)?.Value, "java.lang.String"))
            ? At(locked, "Other code may lock the same object, as equal values are shared. Lock a private final Object.") : null;
}
