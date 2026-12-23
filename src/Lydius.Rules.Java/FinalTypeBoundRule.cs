using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>&lt;T extends String&gt;</c> and <c>List&lt;? extends Integer&gt;</c>.
/// </summary>
[LydiusRule(
    "java/final-type-bound",
    FindingKind.Sast,
    "Bound that nothing can extend",
    Severity.Low,
    "<T extends String> and List<? extends Integer>.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4968",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FinalTypeBoundRule() : JavaNodeRule("type_bound", "wildcard")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.LastOrDefault() is { } bound && node.Text.Contains("extends", StringComparison.Ordinal) && node.Tree.IsAnyType(bound, "java.lang.String", "java.lang.Integer", "java.lang.Long", "java.lang.Double", "java.lang.Boolean", "java.lang.Character", "java.util.Optional", "java.time.LocalDate", "java.util.UUID") && node.NamedChildren.Count(c => !J.IsComment(c)) == 1 && node.Parent?.Parent?.Parent is { Kind: not "formal_parameter" } ? At(node, "Nothing extends this class. Use it itself.") : null;
}
