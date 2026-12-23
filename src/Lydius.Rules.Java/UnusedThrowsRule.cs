using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>throws</c> with the same exception twice, a runtime exception, or one that another in the list covers.
/// </summary>
[LydiusRule(
    "java/unused-throws",
    FindingKind.Sast,
    "Superfluous exception in throws",
    Severity.Low,
    "throws with the same exception twice, a runtime exception, or one that another in the list covers.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1130",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedThrowsRule() : JavaNodeRule("throws")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.ToList() is var types && types.Find(t => J.Simple(t) is "RuntimeException" or "IllegalArgumentException" or "IllegalStateException" or "NullPointerException" or "UnsupportedOperationException" or "IndexOutOfBoundsException" || types.TakeWhile(o => !o.Equals(t)).Any(o => J.Simple(o) == J.Simple(t)) || J.Simple(t) != "Exception" && J.Simple(t) != "Throwable" && types.Exists(o => J.Simple(o) is "Exception" or "Throwable")) is { } extra ? At(extra, "Callers need not know this: it is unchecked, or another type in the list covers it.") : null;
}
