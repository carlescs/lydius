using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Imports of Guava's <c>Optional</c>, <c>Function</c>, <c>Predicate</c>, <c>Supplier</c>, <c>Charsets</c> and
/// <c>Objects</c>.
/// </summary>
[LydiusRule(
    "java/guava-instead-of-java",
    FindingKind.Sast,
    "Guava where Java has the same",
    Severity.Info,
    "Imports of Guava's Optional, Function, Predicate, Supplier, Charsets and Objects.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4738",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class GuavaInsteadOfJavaRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text is "com.google.common.base.Optional" or "com.google.common.base.Function" or "com.google.common.base.Predicate" or "com.google.common.base.Supplier" or "com.google.common.base.Charsets" or "com.google.common.base.Objects" ? At(node, "Java has this itself. Use java.util or java.util.function.") : null;
}
