using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields that every class of the package can change, perhaps by accident.
/// </summary>
[LydiusRule(
    "java/package-private-field",
    FindingKind.Sast,
    "Field without private",
    Severity.Info,
    "Fields that every class of the package can change, perhaps by accident.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2039",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PackagePrivateFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Owner(node)?.Kind == "class_declaration" && !J.Has(node, "private") && !J.Has(node, "public") && !J.Has(node, "protected") && !(J.Has(node, "static") && J.Has(node, "final")) && !J.Annotations(node).Any() ? At(node, "Every class of the package can change it. Say private, or what you mean.") : null;
}
