using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with only static members and no constructor.
/// </summary>
[LydiusRule(
    "java/utility-class-constructor",
    FindingKind.Sast,
    "Utility class that can be created",
    Severity.Low,
    "Classes with only static members and no constructor.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1118",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class UtilityClassConstructorRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Superclass(node) is null && !J.Has(node, "abstract") && !J.Annotations(node).Any() && !J.Interfaces(node).Any() && J.Members(node).ToList() is { Count: > 1 } members && members.TrueForAll(m => m.Kind is "class_declaration" or "enum_declaration" or "interface_declaration" or "record_declaration" or "static_initializer" || m.Kind is "method_declaration" or "field_declaration" && J.Has(m, "static")) && members.Exists(m => m.Kind == "method_declaration") && !members.Exists(m => m.Field("name")?.Text == "main") ? At(node.Field("name")!, "Nobody needs an object of it. Add a private constructor.") : null;
}
