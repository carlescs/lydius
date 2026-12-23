using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// An interface says the same and can be added to any class.
/// </summary>
[LydiusRule(
    "java/abstract-class-as-interface",
    FindingKind.Sast,
    "Abstract class with only abstract methods",
    Severity.Info,
    "An interface says the same and can be added to any class.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1694",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AbstractClassAsInterfaceRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "abstract") && J.Superclass(node) is null && !J.Annotations(node).Any() && J.Members(node).Where(m => !J.IsComment(m)).ToList() is { Count: > 0 } members && members.TrueForAll(m => m.Kind == "method_declaration" && J.Has(m, "abstract") && J.Has(m, "public")) ? At(node.Field("name")!, "Make it an interface.") : null;
}
