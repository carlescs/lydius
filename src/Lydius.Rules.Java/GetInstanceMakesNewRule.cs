using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Static <c>getInstance()</c> without parameters whose body is <c>return new …</c>.
/// </summary>
[LydiusRule(
    "java/get-instance-makes-new",
    FindingKind.Sast,
    "getInstance that creates an object each time",
    Severity.Low,
    "Static getInstance() without parameters whose body is return new ….",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9437",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class GetInstanceMakesNewRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "getInstance" } name && J.Has(node, "static") && J.Parameters(node).Count == 0 && node.Field("body") is { } body && J.Only(body) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault()?.Kind == "object_creation_expression" ? At(name, "Readers expect the same object each time. Name it create or newInstance.") : null;
}
