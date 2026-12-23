using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>equals(@Nonnull Object o)</c>: the contract says that <c>equals(null)</c> is <c>false</c>.
/// </summary>
[LydiusRule(
    "java/equals-parameter-not-null",
    FindingKind.Sast,
    "equals that says it takes no null",
    Severity.Low,
    "equals(@Nonnull Object o): the contract says that equals(null) is false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4454",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class EqualsParameterNotNullRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name")?.Text == "equals" && J.Parameters(node) is [{ } parameter] && J.Annotation(parameter, "Nonnull", "NonNull", "NotNull") is { } annotation ? At(annotation, "equals(null) must be false, so null is allowed. Remove the annotation.") : null;
}
