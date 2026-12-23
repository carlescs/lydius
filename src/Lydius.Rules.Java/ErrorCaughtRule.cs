using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch</c> of <c>Throwable</c>, <c>Error</c>, <c>NullPointerException</c> or
/// <c>IllegalMonitorStateException</c>.
/// </summary>
[LydiusRule(
    "java/error-caught",
    FindingKind.Sast,
    "Error or programming mistake caught",
    Severity.Medium,
    "catch of Throwable, Error, NullPointerException or IllegalMonitorStateException.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1181",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ErrorCaughtRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Caught(node).FirstOrDefault(t => node.Tree.IsAnyType(t, "java.lang.Throwable", "java.lang.Error", "java.lang.NullPointerException", "java.lang.IllegalMonitorStateException", "java.lang.StackOverflowError")) is { } type && !node.Descendants("throw_statement").Any() && !J.IsInTest(node) && !(J.Simple(type) == "Throwable" && node.Field("body")!.Descendants("identifier").Any(i => i.Text == node.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name")?.Text)))
        {
            return At(type, J.Simple(type) is "NullPointerException" or "IllegalMonitorStateException" ? "This hides a mistake in the code. Test for null, or hold the lock." : "This also takes errors that the program cannot go on after. Catch Exception, or less.");
        }

        return null;
    }
}
