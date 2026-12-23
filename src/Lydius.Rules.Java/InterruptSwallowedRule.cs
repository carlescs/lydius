using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch (InterruptedException e)</c> that neither throws nor calls <c>Thread.currentThread().interrupt()</c>:
/// nobody learns that the thread should stop.
/// </summary>
[LydiusRule(
    "java/interrupt-swallowed",
    FindingKind.Sast,
    "InterruptedException swallowed",
    Severity.Medium,
    "catch (InterruptedException e) that neither throws nor calls Thread.currentThread().interrupt(): nobody learns that the thread should stop.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2142",
    Group = "Reliability")]
public sealed class InterruptSwallowedRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Caught(node).Any(t => node.Tree.IsType(t, "java.lang.InterruptedException")) && node.Field("body") is { } body && !body.Descendants().Any(n => n.Kind == "throw_statement" || J.Name(n) is "interrupt") && !J.IsInTest(node) && !(J.Method(node) is { } method && method.Field("name")?.Text == "main")
            ? At(node, "Nobody learns that this thread should stop. Call Thread.currentThread().interrupt(), or throw it on.") : null;
}
