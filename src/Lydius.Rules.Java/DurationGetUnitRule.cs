using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>duration.get(ChronoUnit.MINUTES)</c> throws: only <c>SECONDS</c> and <c>NANOS</c> work.
/// </summary>
[LydiusRule(
    "java/duration-get-unit",
    FindingKind.Sast,
    "Duration.get with a unit it does not know",
    Severity.Medium,
    "duration.get(ChronoUnit.MINUTES) throws: only SECONDS and NANOS work.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9393",
    Group = "Reliability")]
public sealed class DurationGetUnitRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "get" && J.Args(node) is [{ } unit] && unit.Text[(unit.Text.LastIndexOf('.') + 1)..] is ("MINUTES" or "HOURS" or "DAYS" or "MILLIS" or "MICROS" or "HALF_DAYS") and var name && unit.Text.Contains("ChronoUnit", StringComparison.Ordinal) && (J.Is(J.Receiver(node), "java.time.Duration") || J.Receiver(node) is { Kind: "method_invocation" } made && J.IsStaticCall(made, "java.time.Duration", "between", "ofMillis", "ofSeconds", "ofMinutes")) ? At(node, $"This throws an exception: only SECONDS and NANOS work. Use to{char.ToUpperInvariant(name[0])}{name[1..].ToLowerInvariant()}().") : null;
}
