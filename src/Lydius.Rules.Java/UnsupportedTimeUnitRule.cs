using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>instant.plus(1, ChronoUnit.MONTHS)</c> and <c>truncatedTo(ChronoUnit.YEARS)</c>: they throw.
/// </summary>
[LydiusRule(
    "java/unsupported-time-unit",
    FindingKind.Sast,
    "Unit that Instant does not know",
    Severity.High,
    "instant.plus(1, ChronoUnit.MONTHS) and truncatedTo(ChronoUnit.YEARS): they throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8218",
    Group = "Reliability")]
public sealed class UnsupportedTimeUnitRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "plus" or "minus" or "truncatedTo" or "until" && (J.Is(J.Receiver(node), "java.time.Instant") || J.Receiver(node) is { } made && J.IsStaticCall(made, "java.time.Instant", "now")) && J.Arg(node, J.Args(node).Count - 1)?.Text is { } unit && unit[(unit.LastIndexOf('.') + 1)..] is "MONTHS" or "YEARS" or "WEEKS" or "DECADES" or "CENTURIES" && unit.Contains("ChronoUnit", StringComparison.Ordinal) ? At(node, "An Instant only knows units up to days, so this throws. Use a ZonedDateTime.") : null;
}
