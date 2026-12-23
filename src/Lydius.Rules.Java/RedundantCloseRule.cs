using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a.close()</c> for a resource of the <c>try</c> around it.
/// </summary>
[LydiusRule(
    "java/redundant-close",
    FindingKind.Sast,
    "close in a try-with-resources",
    Severity.Info,
    "a.close() for a resource of the try around it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4087",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantCloseRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "close" && J.Args(node).Count == 0 && J.Receiver(node) is { Kind: "identifier" } name && J.VariableOf(name)?.Declaration.Kind == "resource" && node.Parent?.Kind == "expression_statement" && J.Sibling(node.Parent, 1) is null ? At(node, "The try closes it. Remove this.") : null;
}
