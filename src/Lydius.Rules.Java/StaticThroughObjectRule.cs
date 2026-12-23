using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Thread.currentThread().sleep(10)</c>: it always sleeps in the current thread; also static methods of the same
/// file called on a variable.
/// </summary>
[LydiusRule(
    "java/static-through-object",
    FindingKind.Sast,
    "Static member used through an object",
    Severity.Low,
    "Thread.currentThread().sleep(10): it always sleeps in the current thread; also static methods of the same file called on a variable.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2209",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class StaticThroughObjectRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "sleep" or "yield" && J.Receiver(node) is { } receiver && (J.Is(receiver, "java.lang.Thread") || J.Name(receiver) == "currentThread") || J.Receiver(node) is { Kind: "identifier" } variable && J.Simple(J.TypeOf(variable)) is { Length: > 0 } type && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == type) is { } declared && J.MethodNamed(declared, J.Name(node), J.Args(node).Count) is { } method && J.Has(method, "static") ? At(node, "This is static: the object does not matter. Write the name of the class.") : null;
}
