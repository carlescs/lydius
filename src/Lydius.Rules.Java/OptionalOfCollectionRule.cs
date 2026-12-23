using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Optional&lt;List&lt;A&gt;&gt;</c>: an empty list already says there is nothing.
/// </summary>
[LydiusRule(
    "java/optional-of-collection",
    FindingKind.Sast,
    "Optional of a collection",
    Severity.Low,
    "Optional<List<A>>: an empty list already says there is nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9404",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class OptionalOfCollectionRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type") is { Kind: "generic_type" } type && node.Tree.IsType(type, "java.util.Optional") && type.NamedChildren.Last().NamedChildren.FirstOrDefault() is { } inner && (inner.Kind == "array_type" || node.Tree.IsAnyType(inner, "java.util.List", "java.util.Set", "java.util.Map", "java.util.Collection")) ? At(type, "An empty one already says there is nothing. Return it without Optional.") : null;
}
