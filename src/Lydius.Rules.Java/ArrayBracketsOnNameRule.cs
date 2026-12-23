using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>int a[]</c> instead of <c>int[] a</c>.
/// </summary>
[LydiusRule(
    "java/array-brackets-on-name",
    FindingKind.Sast,
    "Brackets after the name",
    Severity.Info,
    "int a[] instead of int[] a.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1197",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class ArrayBracketsOnNameRule() : JavaNodeRule("variable_declarator", "formal_parameter", "method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("dimensions") is { } brackets ? At(brackets, "The brackets belong to the type: int[] a.") : null;
}
