using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>public</c> fields that are not <c>final</c>, and <c>public static final</c> arrays (JPA and Jackson classes
/// without methods are left out).
/// </summary>
[LydiusRule(
    "java/mutable-public-field",
    FindingKind.Sast,
    "Public field that anyone can change",
    Severity.Low,
    "public fields that are not final, and public static final arrays (JPA and Jackson classes without methods are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1104",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MutablePublicFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && !J.Annotations(node).Any() && (!J.Has(node, "final") && J.Members(J.Owner(node)).Any(m => m.Kind == "method_declaration") || J.Has(node, "static") && !J.Has(node, "final") || J.Has(node, "static") && node.Field("type")?.Kind == "array_type" && node.Field("declarator")?.Field("value") is { } value && !value.Text.EndsWith("[0]", StringComparison.Ordinal) && !value.Text.EndsWith("{}", StringComparison.Ordinal)) ? At(node, "Anyone can change this. Make it private, or final and unmodifiable.") : null;
}
