using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Nobody can extend the class, so <c>protected</c> only opens it to the package.
/// </summary>
[LydiusRule(
    "java/protected-in-final",
    FindingKind.Sast,
    "protected member of a final class",
    Severity.Low,
    "Nobody can extend the class, so protected only opens it to the package.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2156",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ProtectedInFinalRule() : JavaNodeRule("field_declaration", "method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "protected") && J.Annotation(node, "Override") is null && J.Has(J.Owner(node)!, "final") && J.Superclass(J.Owner(node)) is null && J.Owner(node)!.Kind == "class_declaration" ? At(node, "Nobody can extend this class. Make it private.") : null;
}
