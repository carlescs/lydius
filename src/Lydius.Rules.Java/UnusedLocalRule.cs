using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Local variables that nothing reads after they are declared.
/// </summary>
[LydiusRule(
    "java/unused-local",
    FindingKind.Sast,
    "Unused local variable",
    Severity.Low,
    "Local variables that nothing reads after they are declared.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1481",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedLocalRule() : JavaNodeRule("variable_declarator")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "local_variable_declaration" } declaration && node.Field("name") is { } name && name.Text != "_" && declaration.Parent is { } scope && scope.Descendants("identifier").Count(i => i.Text == name.Text) == 1 && J.Count(node.Tree, name.Text) > 0 && J.Annotation(declaration, "Cleanup") is null && !scope.Descendants("ERROR").Any() ? At(name, $"Nothing uses {name.Text}. Remove it.") : null;
}
