using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (int i…) { list.set(i, f(list.get(i))); }</c>, which <c>replaceAll</c> does.
/// </summary>
[LydiusRule(
    "java/list-replaced-by-index",
    FindingKind.Sast,
    "List changed by index in a loop",
    Severity.Low,
    "for (int i…) { list.set(i, f(list.get(i))); }, which replaceAll does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9411",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ListReplacedByIndexRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(J.Only(node.Field("body"))) is { } only && J.Name(only) == "set" && J.IsList(J.Receiver(only)) && J.Args(only) is [{ Kind: "identifier" } index, { } value] && value.Descendants("method_invocation").Append(value).Any(c => J.Name(c) == "get" && J.Same(J.Receiver(c), J.Receiver(only)) && J.Arg(c, 0)?.Text == index.Text) ? At(node, "Use list.replaceAll(…).") : null;
}
