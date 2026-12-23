using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new A().getClass()</c>.
/// </summary>
[LydiusRule(
    "java/object-only-for-class",
    FindingKind.Sast,
    "Object made only for its class",
    Severity.Low,
    "new A().getClass().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2133",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ObjectOnlyForClassRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "getClass" && J.Receiver(node) is { Kind: "object_creation_expression" } created && !created.NamedChildren.Any(c => c.Kind == "class_body") ? At(node, $"Write {J.Simple(created.Field("type"))}.class.") : null;
}
