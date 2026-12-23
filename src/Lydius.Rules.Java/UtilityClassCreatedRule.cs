using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Util()</c> where all methods of <c>Util</c>, in the same file, are static.
/// </summary>
[LydiusRule(
    "java/utility-class-created",
    FindingKind.Sast,
    "Object of a class with only static methods",
    Severity.Low,
    "new Util() where all methods of Util, in the same file, are static.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2440",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UtilityClassCreatedRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !node.NamedChildren.Any(c => c.Kind == "class_body") && J.Simple(node.Field("type")) is { Length: > 0 } name && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == name) is { } type && J.Superclass(type) is null && !J.Interfaces(type).Any() && J.Members(type).ToList() is { Count: > 0 } members && members.TrueForAll(m => m.Kind is "method_declaration" or "field_declaration" && J.Has(m, "static")) ? At(node, "Everything in it is static. Use the class itself.") : null;
}
