using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Drivers need not support it, and some read the next row to know: use the answer of <c>next()</c>.
/// </summary>
[LydiusRule(
    "java/result-set-is-last",
    FindingKind.Sast,
    "ResultSet.isLast",
    Severity.Low,
    "Drivers need not support it, and some read the next row to know: use the answer of next().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2232",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ResultSetIsLastRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "isLast" && J.Args(node).Count == 0 && J.Is(J.Receiver(node), "java.sql.ResultSet") ? At(node, "Not every driver supports it, and some read a row to know. Use the answer of next().") : null;
}
