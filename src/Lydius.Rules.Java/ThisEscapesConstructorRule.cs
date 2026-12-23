using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constructors that pass <c>this</c> to other code before they are done.
/// </summary>
[LydiusRule(
    "java/this-escapes-constructor",
    FindingKind.Sast,
    "this given away in a constructor",
    Severity.Medium,
    "Constructors that pass this to other code before they are done.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3366",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ThisEscapesConstructorRule() : JavaNodeRule("this")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "argument_list", Parent: { } call } && call.Kind is "method_invocation" or "object_creation_expression" && J.Function(node) is { Kind: "constructor_declaration" } ? At(node, "Others see the object before it is complete. Do this in a method.") : null;
}
