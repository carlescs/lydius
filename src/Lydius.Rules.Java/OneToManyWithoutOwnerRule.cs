using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// JPA then makes a table between the two.
/// </summary>
[LydiusRule(
    "java/one-to-many-without-owner",
    FindingKind.Sast,
    "@OneToMany without mappedBy",
    Severity.Low,
    "JPA then makes a table between the two.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8948",
    Group = "Persistence",
    IsCodeSmell = true)]
public sealed class OneToManyWithoutOwnerRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "OneToMany") is { } annotation && J.Element(annotation, "mappedBy") is null && J.Annotation(node, "JoinColumn", "JoinTable", "JoinColumns") is null ? At(annotation, "JPA makes a table between the two. Add mappedBy, or @JoinColumn.") : null;
}
