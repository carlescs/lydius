using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>collect(Collectors.toUnmodifiableList())</c>, which <c>toList()</c> does since Java 16.
/// </summary>
[LydiusRule(
    "java/stream-to-list",
    FindingKind.Sast,
    "Collector for an unmodifiable list",
    Severity.Info,
    "collect(Collectors.toUnmodifiableList()), which toList() does since Java 16.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6204",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StreamToListRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "collect" && J.Arg(node, 0) is { } collector && J.Name(collector) is "toUnmodifiableList" or "toList" && J.Args(collector).Count == 0 ? At(node, "Use toList() (Java 16), if nobody changes the result.") : null;
}
