using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Inner classes that are <c>Serializable</c> drag the outer object along.
/// </summary>
[LydiusRule(
    "java/inner-serializable-class",
    FindingKind.Sast,
    "Serializable inner class that is not static",
    Severity.Medium,
    "Inner classes that are Serializable drag the outer object along.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2059",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InnerSerializableClassRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "class_body", Parent: { Kind: "class_declaration" } outer } && !J.Has(node, "static") && J.Implements(node, "java.io.Serializable") && !J.Implements(outer, "java.io.Serializable") && J.Superclass(outer) is null ? At(node.Field("name")!, "Saving it also saves the outer object, which cannot be. Make it static.") : null;
}
