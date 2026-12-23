using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>static</c> fields set to a new object of a class of the same file that extends this one: two threads loading
/// them wait for each other.
/// </summary>
[LydiusRule(
    "java/subclass-used-while-loading",
    FindingKind.Sast,
    "Static field that needs a subclass",
    Severity.Medium,
    "static fields set to a new object of a class of the same file that extends this one: two threads loading them wait for each other.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2390",
    Group = "Reliability")]
public sealed class SubclassUsedWhileLoadingRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "static") && node.Field("declarator")?.Field("value") is { Kind: "object_creation_expression" } created && J.Owner(node) is { } type && J.Simple(created.Field("type")) is { } name && node.Tree.Nodes("class_declaration").Any(c => c.Field("name")?.Text == name && J.Simple(J.Superclass(c)) == type.Field("name")?.Text) ? At(created, "Loading either class needs the other, so two threads can wait for each other for ever.") : null;
}
