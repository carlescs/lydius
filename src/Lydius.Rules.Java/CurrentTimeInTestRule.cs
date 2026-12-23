using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>LocalDate.now()</c> and the like in tests: they fail on some days.
/// </summary>
[LydiusRule(
    "java/current-time-in-test",
    FindingKind.Sast,
    "Clock read in a test",
    Severity.Low,
    "LocalDate.now() and the like in tests: they fail on some days.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8692",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CurrentTimeInTestRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "now" && J.Args(node).Count == 0 && J.Receiver(node)?.Text is "LocalDate" or "LocalDateTime" or "Instant" or "ZonedDateTime" or "LocalTime" or "OffsetDateTime" && J.IsInTest(node) ? At(node, "It can fail on another day or hour. Use a fixed date, or a fixed Clock.") : null;
}
