using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Iterator.next()</c> methods that neither throw it nor call another <c>next</c> or <c>get</c>.
/// </summary>
[LydiusRule(
    "java/next-without-exception",
    FindingKind.Sast,
    "next that never throws NoSuchElementException",
    Severity.Medium,
    "Iterator.next() methods that neither throw it nor call another next or get.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2272",
    Group = "Reliability")]
public sealed class NextWithoutExceptionRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "next" } name && J.Parameters(node).Count == 0 && J.Owner(node) is { } type && J.Implements(type, "java.util.Iterator") && node.Field("body") is { } body && !body.Descendants().Any(n => n.Kind == "throw_statement" || n.Kind == "method_invocation") ? At(name, "At the end, callers expect a NoSuchElementException. Throw it.") : null;
}
