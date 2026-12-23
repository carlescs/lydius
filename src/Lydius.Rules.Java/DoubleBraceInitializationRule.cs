using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new HashMap&lt;&gt;() {{ put(…); }}</c> makes a class that keeps the outer object alive.
/// </summary>
[LydiusRule(
    "java/double-brace-initialization",
    FindingKind.Sast,
    "Double brace initialization",
    Severity.Low,
    "new HashMap<>() {{ put(…); }} makes a class that keeps the outer object alive.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3599",
    Group = "Reliability")]
public sealed class DoubleBraceInitializationRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "class_body") is { } body && body.NamedChildren.Where(c => !J.IsComment(c)).ToList() is [{ Kind: "block" }] ? At(node, "This makes a class that keeps the outer object alive. Use Map.of or List.of.") : null;
}
