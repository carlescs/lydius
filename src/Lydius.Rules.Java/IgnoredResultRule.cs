using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Calls of methods that only give a result as a statement: <c>text.trim();</c>, <c>list.stream().map(…);</c>,
/// <c>file.delete();</c>, <c>lock.tryLock();</c>.
/// </summary>
[LydiusRule(
    "java/ignored-result",
    FindingKind.Sast,
    "Result ignored",
    Severity.Medium,
    "Calls of methods that only give a result as a statement: text.trim();, list.stream().map(…);, file.delete();, lock.tryLock();.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2201",
    Group = "Reliability")]
public sealed class IgnoredResultRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && J.Name(call) is { } name && J.Receiver(call) is { } receiver && (J.IsString(receiver) && name is "trim" or "strip" or "replace" or "replaceAll" or "concat" or "toLowerCase" or "toUpperCase" or "substring" or "split" or "isEmpty" or "length" or "equals" or "contains" or "startsWith"
            || J.Is(receiver, "java.math.BigDecimal", "java.math.BigInteger") && name is "add" or "subtract" or "multiply" or "divide" or "setScale" or "negate"
            || J.Is(receiver, "java.time.LocalDate", "java.time.LocalDateTime", "java.time.Instant", "java.time.ZonedDateTime", "java.time.Duration") && (name.StartsWith("plus", StringComparison.Ordinal) || name.StartsWith("minus", StringComparison.Ordinal) || name.StartsWith("with", StringComparison.Ordinal))
            || J.Is(receiver, "java.util.concurrent.locks.Lock", "java.util.concurrent.locks.ReentrantLock") && name == "tryLock" || J.Is(receiver, "java.util.concurrent.CountDownLatch") && name == "await" && J.Args(call).Count == 2) && !J.IsInTest(node)
            ? At(node, $"{name} changes nothing; it returns the result, which is lost here.") : null;
}
