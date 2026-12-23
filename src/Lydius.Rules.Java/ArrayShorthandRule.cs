using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>int[] a = new int[] { 1 }</c>.
/// </summary>
[LydiusRule(
    "java/array-shorthand",
    FindingKind.Sast,
    "Array type written twice",
    Severity.Info,
    "int[] a = new int[] { 1 }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9439",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ArrayShorthandRule() : JavaNodeRule("variable_declarator")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("value") is { Kind: "array_creation_expression" } array && array.Field("value") is not null && node.Parent?.Field("type")?.Kind == "array_type" ? At(array, "Write { … } alone.") : null;
}
