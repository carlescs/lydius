using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Iterable.iterator()</c> with <c>return this;</c>: the object can be walked only once.
/// </summary>
[LydiusRule(
    "java/iterator-returns-this",
    FindingKind.Sast,
    "iterator that returns this",
    Severity.Medium,
    "Iterable.iterator() with return this;: the object can be walked only once.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4348",
    Group = "Reliability")]
public sealed class IteratorReturnsThisRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "iterator" } name && J.Parameters(node).Count == 0 && J.Implements(J.Owner(node), "java.lang.Iterable") && node.Field("body") is { } body && J.Only(body) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault()?.Kind == "this" ? At(name, "A second loop over this goes on where the first stopped. Return a new iterator.") : null;
}
