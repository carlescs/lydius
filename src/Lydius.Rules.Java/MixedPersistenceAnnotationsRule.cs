using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Entities with <c>@Id</c> or <c>@Column</c> on fields and on getters: the provider only reads those of the place
/// where <c>@Id</c> is.
/// </summary>
[LydiusRule(
    "java/mixed-persistence-annotations",
    FindingKind.Sast,
    "JPA annotations on fields and getters",
    Severity.Medium,
    "Entities with @Id or @Column on fields and on getters: the provider only reads those of the place where @Id is.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2206",
    Group = "Persistence")]
public sealed class MixedPersistenceAnnotationsRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Entity") is not null && J.Members(node).Any(m => m.Kind == "field_declaration" && J.Annotation(m, Names) is not null) && J.Members(node).FirstOrDefault(m => m.Kind == "method_declaration" && J.Annotation(m, Names) is not null) is { } getter && !J.Members(node).Any(m => J.Annotation(m, "Access") is not null) && J.Annotation(node, "Access") is null ? At(getter.Field("name")!, "The fields have annotations too, and only one place is read. Put them all on fields or all on getters.") : null;

    private static readonly string[] Names = ["Id", "Column", "ManyToOne", "OneToMany", "ManyToMany", "OneToOne", "Basic"];
}
