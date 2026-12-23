using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with fields whose parent, in the same file, has an <c>equals</c> they do not override.
/// </summary>
[LydiusRule(
    "java/equals-not-overridden",
    FindingKind.Sast,
    "Subclass with fields that equals ignores",
    Severity.Medium,
    "Classes with fields whose parent, in the same file, has an equals they do not override.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2160",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EqualsNotOverriddenRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Simple(J.Superclass(node)) is { Length: > 0 } parent && J.MethodNamed(node, "equals", 1) is null && J.Members(node).Any(m => m.Kind == "field_declaration" && !J.Has(m, "static")) && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == parent) is { } declared && J.MethodNamed(declared, "equals", 1) is not null ? At(node.Field("name")!, $"Its fields do not count in the equals of {parent}. Override equals and hashCode.") : null;
}
