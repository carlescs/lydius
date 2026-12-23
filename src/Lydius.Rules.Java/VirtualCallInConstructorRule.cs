using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constructors that call a method of the class that subclasses may override: it runs before their fields are set.
/// </summary>
[LydiusRule(
    "java/virtual-call-in-constructor",
    FindingKind.Sast,
    "Overridable method called in a constructor",
    Severity.Medium,
    "Constructors that call a method of the class that subclasses may override: it runs before their fields are set.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1699",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class VirtualCallInConstructorRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Receiver(node) is null or { Kind: "this" } && J.Function(node) is { Kind: "constructor_declaration" } constructor && J.Owner(constructor) is { Kind: "class_declaration" } type && !J.Has(type, "final") && J.MethodNamed(type, J.Name(node), J.Args(node).Count) is { } method && !J.Has(method, "private") && !J.Has(method, "final") && !J.Has(method, "static") && !J.Has(constructor, "private") && !node.Ancestors().Any(a => a.Kind == "explicit_constructor_invocation") ? At(node, "In a subclass this runs before its fields are set. Make the method private or final.") : null;
}
