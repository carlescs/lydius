using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>entityManager.merge(entity);</c>: later changes to <c>entity</c> are not saved; those to the result are.
/// </summary>
[LydiusRule(
    "java/merge-result-ignored",
    FindingKind.Sast,
    "Result of merge ignored",
    Severity.Medium,
    "entityManager.merge(entity);: later changes to entity are not saved; those to the result are.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8975",
    Group = "Persistence")]
public sealed class MergeResultIgnoredRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { } call && J.Name(call) == "merge" && J.Args(call) is [{ Kind: "identifier" } entity] && J.Is(J.Receiver(call), "javax.persistence.EntityManager", "jakarta.persistence.EntityManager") && node.Parent is { } block && block.NamedChildren.SkipWhile(s => !s.Equals(node)).Skip(1).Any(s => s.Descendants("method_invocation").Any(c => J.Receiver(c)?.Text == entity.Text && J.Name(c).StartsWith("set", StringComparison.Ordinal))) ? At(node, $"Later changes to {entity.Text} are not saved. Use what merge returns.") : null;
}
