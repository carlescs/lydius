using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if (a) { return true; } else { return false; }</c>.
/// </summary>
[LydiusRule(
    "java/if-returning-booleans",
    FindingKind.Sast,
    "if that returns true or false",
    Severity.Low,
    "if (a) { return true; } else { return false; }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1126",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IfReturningBooleansRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Literal(node.Field("consequence")) is { } first && (node.Field("alternative") is { } other ? Literal(other) : J.Sibling(node, 1) is { Kind: "return_statement" } next ? Literal(next) : null) is { } second && first != second && !(node.Parent?.Kind == "if_statement") && !(node.Field("alternative") is null && J.Sibling(node, -1)?.Kind == "if_statement") && node.Parent is { Kind: "block" } ? At(node, "Return the condition itself.") : null;

    private static string? Literal(JavaNode? body) => J.Only(body) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault() is { Kind: "true" or "false" } value ? value.Kind : null;
}
