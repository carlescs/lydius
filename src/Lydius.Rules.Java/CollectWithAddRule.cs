using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>stream.forEach(list::add)</c>: it breaks in parallel streams.
/// </summary>
[LydiusRule(
    "java/collect-with-add",
    FindingKind.Sast,
    "Stream that adds to a list",
    Severity.Low,
    "stream.forEach(list::add): it breaks in parallel streams.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2203",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CollectWithAddRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "forEach" && J.Receiver(node)?.Kind == "method_invocation" && J.Arg(node, 0) is { Kind: "method_reference" } reference && reference.Text.EndsWith("::add", StringComparison.Ordinal) ? At(node, "Use toList() or collect, which also work in parallel.") : null;
}
