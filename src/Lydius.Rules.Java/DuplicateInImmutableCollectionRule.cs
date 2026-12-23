using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Set.of("a", "a")</c> and <c>Map.of("a", 1, "a", 2)</c> throw.
/// </summary>
[LydiusRule(
    "java/duplicate-in-immutable-collection",
    FindingKind.Sast,
    "Same key or element twice in Map.of or Set.of",
    Severity.High,
    "Set.of(\"a\", \"a\") and Map.of(\"a\", 1, \"a\", 2) throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9361",
    Group = "Reliability")]
public sealed class DuplicateInImmutableCollectionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsStaticCall(node, "java.util.Set", "of") ? J.Args(node) : J.IsStaticCall(node, "java.util.Map", "of") ? [.. J.Args(node).Where((_, i) => i % 2 == 0)] : null) is { } keys && keys.Where(k => J.IsLiteral(k) || k.Kind is "field_access" or "identifier").GroupBy(k => k.Text, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } repeated ? At(repeated.Last(), "The same key twice makes this throw. Remove one, or fix the copy.") : null;
}
