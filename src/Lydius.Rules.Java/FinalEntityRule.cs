using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>final</c> on <c>@Entity</c> classes and their methods: lazy loading needs a subclass.
/// </summary>
[LydiusRule(
    "java/final-entity",
    FindingKind.Sast,
    "final JPA entity",
    Severity.Medium,
    "final on @Entity classes and their methods: lazy loading needs a subclass.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8947",
    Group = "Persistence")]
public sealed class FinalEntityRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Entity") is not null && J.Has(node, "final") ? At(node.Field("name")!, "The persistence provider makes a subclass to load it lazily. Remove final.") : null;
}
